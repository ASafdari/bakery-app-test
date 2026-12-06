using Bakery.Scheduling;
using Bakery.SharedKernel;
using Microsoft.EntityFrameworkCore;

namespace Bakery.Ordering;

/// <summary>The confirmation page for whoever holds the order's link (AC-003).</summary>
public sealed class OrderConfirmations(OrderingDbContext db, ScheduleService schedule)
{
    private static readonly Error NotFound = new("ordering.not_found", "We couldn't find that order.", ErrorKind.NotFound);

    /// <summary>A wrong token gets the same answer as a missing order, so links can't be probed (design, Security).</summary>
    public async Task<Result<ConfirmationDto>> GetAsync(Guid id, string? token, CancellationToken ct)
    {
        var order = await db.Orders.AsNoTracking()
            .Where(o => o.Id == id)
            .Select(o => new
            {
                o.Code,
                o.Status,
                o.PickupDate,
                o.SlotStart,
                o.Email,
                o.TotalCents,
                o.ConfirmationTokenHash,
                Lines = o.Lines.OrderBy(l => l.LineNo).Select(l => new ConfirmationLineDto(l.ProductName, l.UnitPriceCents, l.Quantity)).ToList(),
            })
            .SingleOrDefaultAsync(ct);
        if (order is null || !OrderToken.Matches(token ?? "", order.ConfirmationTokenHash))
        {
            return Result<ConfirmationDto>.Fail(NotFound);
        }

        // Cancelling stops at the ordering cutoff on the day before pickup (spec, Goals; AC-009 in slice 5).
        var cutoff = (await schedule.GetAsync(ct)).CutoffDayBefore;
        return Result<ConfirmationDto>.Ok(new ConfirmationDto(order.Code, order.Status, order.PickupDate, order.SlotStart, order.Email ?? "",
            order.Lines, order.TotalCents, order.PickupDate.AddDays(-1), cutoff));
    }
}
