using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using Bakery.Catalog;
using Bakery.Scheduling;
using Bakery.Settings;
using Bakery.SharedKernel;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Bakery.Ordering;

/// <summary>Places a customer's order (AC-003) without ever overbooking a slot (AC-004, ADR 0005).</summary>
public sealed partial class PlaceOrderHandler(OrderingDbContext db, CatalogService catalog, ScheduleService schedule, SettingsService settings,
    TimeProvider time, ILogger<PlaceOrderHandler> log)
{
    private const int CodeAttempts = 10;
    private static readonly RandomNumberGenerator Rng = RandomNumberGenerator.Create();

    public async Task<Result<PlacedOrderDto>> HandleAsync(PlaceOrderRequest req, CancellationToken ct)
    {
        var validation = OrderRules.Validate(req);
        if (validation.Value is not { } order)
        {
            return Rejected(validation.Error!); // no Value means Validate returned Fail
        }

        // Same-day orders never happen (AC-005), so customers are offered tomorrow to 7 days ahead (AC-002).
        var today = (await settings.GetClockAsync(ct)).Today;
        if (order.Date <= today || order.Date > today.AddDays(BookingWindow.DaysAhead))
        {
            return Rejected(Invalid("date", $"Choose a pickup day from tomorrow to {BookingWindow.DaysAhead} days ahead."));
        }

        var products = await catalog.GetForOrderAsync([.. order.Lines.Select(l => l.ProductId)], ct);
        var priced = OrderRules.PriceLines(order.Lines, products);
        if (priced.Value is not { } lines)
        {
            return Rejected(priced.Error!); // no Value means PriceLines returned Fail
        }

        var plan = await schedule.GetSlotPlanAsync(order.Date, ct);
        if (plan.Closed)
        {
            return Rejected(new Error("ordering.day_closed", "The bakery is closed that day. Choose another day.", ErrorKind.Conflict));
        }

        if (!plan.Starts.Contains(order.SlotStart))
        {
            return Rejected(Invalid("slotStart", "Choose one of the listed pickup times."));
        }

        if (plan.TooLate)
        {
            return Rejected(new Error("ordering.cutoff_passed", "Orders for that day have closed. Choose a later day.", ErrorKind.Conflict));
        }

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        if (!await TakePlaceAsync(order.Date, order.SlotStart, plan.Capacity, ct))
        {
            return Rejected(new Error("ordering.slot_full", "That pickup time just filled up. Choose another.", ErrorKind.Conflict));
        }

        var token = OrderToken.New();
        var now = time.GetUtcNow();
        var row = new OrderRow
        {
            Id = Guid.CreateVersion7(now),
            Code = await NewCodeAsync(order.Date, ct),
            PickupDate = order.Date,
            SlotStart = order.SlotStart,
            Status = OrderStatus.Reserved,
            Name = order.Name,
            Email = order.Email,
            Phone = order.Phone,
            TotalCents = lines.Sum(l => l.UnitPriceCents * l.Quantity),
            ConfirmationTokenHash = token.Hash,
            CreatedAt = now,
        };
        row.Lines.AddRange(lines.Select(l => new OrderLineRow
        {
            OrderId = row.Id,
            LineNo = l.LineNo,
            ProductId = l.ProductId,
            ProductName = l.ProductName,
            UnitPriceCents = l.UnitPriceCents,
            Quantity = l.Quantity,
        }));
        db.Orders.Add(row);
        db.Outbox.Add(new OutboxRow
        {
            Id = Guid.CreateVersion7(now),
            Type = "OrderPlaced",
            Payload = JsonSerializer.Serialize(new { orderId = row.Id }),
            CreatedAt = now,
        });
        await db.SaveChangesAsync(ct);
        // Delivered on commit; the counter's live view refetches that date (ADR 0004).
        var date = order.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        await db.Database.ExecuteSqlAsync($"SELECT pg_notify('orders_changed', {date})", ct);
        await tx.CommitAsync(ct);

        LogOrderPlaced(row.Id, row.Code);
        return Result<PlacedOrderDto>.Ok(new PlacedOrderDto(row.Id, row.Code, token.Value));
    }

    /// <summary>
    /// One more order in the slot, only while it's below capacity. Concurrent orders queue on the counter row, and
    /// each re-checks <c>booked &lt; capacity</c> after the one before commits, so the last place goes once (ADR 0005).
    /// </summary>
    private async Task<bool> TakePlaceAsync(DateOnly date, TimeOnly start, int capacity, CancellationToken ct)
    {
        await db.Database.ExecuteSqlAsync(
            $"INSERT INTO ordering.slot_counters (pickup_date, slot_start, booked) VALUES ({date}, {start}, 0) ON CONFLICT DO NOTHING", ct);
        var updated = await db.Database.ExecuteSqlAsync(
            $"UPDATE ordering.slot_counters SET booked = booked + 1 WHERE pickup_date = {date} AND slot_start = {start} AND booked < {capacity}", ct);
        return updated == 1;
    }

    /// <summary>A code not yet used on that pickup date; the unique index backs this up.</summary>
    private async Task<string> NewCodeAsync(DateOnly date, CancellationToken ct)
    {
        for (var attempt = 0; attempt < CodeAttempts; attempt++)
        {
            var code = OrderCode.New(Rng);
            if (!await db.Orders.AnyAsync(o => o.PickupDate == date && o.Code == code, ct))
            {
                return code;
            }
        }

        // 32^4 codes for at most a few hundred orders a day: reaching this means something else is wrong.
        throw new InvalidOperationException($"No free order code for {date} after {CodeAttempts} attempts.");
    }

    private Result<PlacedOrderDto> Rejected(Error error)
    {
        LogOrderRejected(error.Code);
        return Result<PlacedOrderDto>.Fail(error);
    }

    private static Error Invalid(string field, string message) =>
        new("ordering.validation", "Check the highlighted fields.", ErrorKind.Validation, new Dictionary<string, string[]> { [field] = [message] });

    // Order id and code only: no names or contact details in logs (design, Security).
    [LoggerMessage(EventName = "OrderPlaced", Level = LogLevel.Information, Message = "Order {OrderId} placed with code {Code}")]
    private partial void LogOrderPlaced(Guid orderId, string code);

    [LoggerMessage(EventName = "OrderRejected", Level = LogLevel.Information, Message = "Order rejected: {Reason}")]
    private partial void LogOrderRejected(string reason);
}
