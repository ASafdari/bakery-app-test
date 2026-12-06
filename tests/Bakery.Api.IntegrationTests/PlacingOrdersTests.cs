using System.Net;
using System.Net.Http.Json;
using Bakery.Catalog;
using Bakery.Ordering;
using Bakery.Scheduling;
using Bakery.SharedKernel;
using Microsoft.AspNetCore.Mvc;
using Npgsql;

namespace Bakery.Api.IntegrationTests;

public sealed class PlacingOrdersTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>, IDisposable
{
    private static readonly Uri Orders = new("/api/orders", UriKind.Relative);
    private readonly ApiHost _api = new(postgres.ConnectionString, new FixedTime(Shop.Morning));
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Customer_places_an_order_and_sees_it_on_the_confirmation_page()
    {
        await Shop.SetWeek(_api, Shop.Week(), Ct);
        var rye = await Shop.AddBread(_api, Ct, "Seeded rye", "4,80");
        var baguette = await Shop.AddBread(_api, Ct, "Baguette", "1,90");
        var order = Shop.Order(rye, "2026-11-28", "09:30") with { Lines = [new(rye, 1), new(baguette, 2)] };

        var response = await Shop.Customer(_api).PostAsJsonAsync(Orders, order, Json.Options, Ct);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var placed = (await response.Content.ReadFromJsonAsync<PlacedOrderDto>(Json.Options, Ct))!;
        Assert.Matches("^[A-HJ-NP-Z2-9]{4}$", placed.Code);
        var confirmation = await Confirmation(placed.OrderId, placed.ConfirmationToken);
        Assert.Equal(new ConfirmationDto(placed.Code, OrderStatus.Reserved, Shop.Day("2026-11-28"), new TimeOnly(9, 30), "ana.ruiz@example.com",
            [new("Seeded rye", 480, 1), new("Baguette", 190, 2)], 860, Shop.Day("2026-11-27"), new TimeOnly(18, 0)),
            confirmation, new ConfirmationComparer());
    }

    [Fact]
    public async Task A_wrong_confirmation_token_gets_the_same_not_found_as_a_missing_order()
    {
        await Shop.SetWeek(_api, Shop.Week(), Ct);
        var placed = await Place(Shop.Order(await Shop.AddBread(_api, Ct)));

        var wrongToken = await _api.CreateClient().GetAsync(ConfirmationUri(placed.OrderId, OrderToken.New().Value), Ct);
        var noOrder = await _api.CreateClient().GetAsync(ConfirmationUri(Guid.NewGuid(), placed.ConfirmationToken), Ct);

        await AssertProblem(wrongToken, HttpStatusCode.NotFound, "ordering.not_found");
        await AssertProblem(noOrder, HttpStatusCode.NotFound, "ordering.not_found");
    }

    [Fact]
    public async Task Existing_orders_keep_the_bread_name_and_price_they_were_ordered_at()
    {
        await Shop.SetWeek(_api, Shop.Week(), Ct);
        var rye = await Shop.AddBread(_api, Ct, "Seeded rye", "4,80");
        var placed = await Place(Shop.Order(rye, quantity: 2));

        var edit = await _api.ClientWith(Permissions.AdminCatalog).PutAsJsonAsync(new Uri($"/api/admin/products/{rye}", UriKind.Relative),
            new ProductInput("Rye with seeds", null, "5,20", 6, true), Json.Options, Ct);
        edit.EnsureSuccessStatusCode();

        var confirmation = await Confirmation(placed.OrderId, placed.ConfirmationToken);
        Assert.Equal([new ConfirmationLineDto("Seeded rye", 480, 2)], confirmation.Lines);
        Assert.Equal(960, confirmation.TotalCents);
    }

    [Fact]
    public async Task Rejects_bad_details_next_to_each_field_and_saves_nothing()
    {
        await Shop.SetWeek(_api, Shop.Week(), Ct);
        var order = Shop.Order(await Shop.AddBread(_api, Ct), "2026-11-26", "08:00", name: " ", email: "ana@", phone: "call me");

        var response = await Shop.Customer(_api).PostAsJsonAsync(Orders, order, Json.Options, Ct);

        await AssertProblem(response, HttpStatusCode.BadRequest, "ordering.validation", "name", "email", "phone");
        Assert.Equal(15, (await Slot("2026-11-26", "08:00")).Remaining);
    }

    [Fact]
    public async Task Rejects_more_bread_than_one_order_may_take_and_bread_that_is_off_sale()
    {
        await Shop.SetWeek(_api, Shop.Week(), Ct);
        var rye = await Shop.AddBread(_api, Ct, max: 2);
        var baguette = await Shop.AddBread(_api, Ct, "Baguette", "1,90");
        await _api.ClientWith(Permissions.AdminCatalog).PutAsJsonAsync(new Uri($"/api/admin/products/{baguette}", UriKind.Relative),
            new ProductInput("Baguette", null, "1,90", 6, false), Json.Options, Ct);

        var tooMany = await Shop.Customer(_api).PostAsJsonAsync(Orders, Shop.Order(rye, quantity: 3), Json.Options, Ct);
        var offSale = await Shop.Customer(_api).PostAsJsonAsync(Orders, Shop.Order(baguette), Json.Options, Ct);

        await AssertProblem(tooMany, HttpStatusCode.BadRequest, "ordering.quantity_over_max", $"lines.{rye}");
        await AssertProblem(offSale, HttpStatusCode.BadRequest, "ordering.product_unavailable", $"lines.{baguette}");
    }

    [Fact]
    public async Task Refuses_tomorrow_once_the_cutoff_has_passed()
    {
        await Shop.SetWeek(_api, Shop.Week(cutoff: new TimeOnly(9, 30)), Ct); // 09:30 today has passed at 10:00
        var rye = await Shop.AddBread(_api, Ct);

        var response = await Shop.Customer(_api).PostAsJsonAsync(Orders, Shop.Order(rye, "2026-11-25"), Json.Options, Ct);

        await AssertProblem(response, HttpStatusCode.Conflict, "ordering.cutoff_passed");
    }

    [Theory]
    [InlineData("2026-11-24", "date")] // today: same-day orders never happen (AC-005)
    [InlineData("2026-12-02", "date")] // 8 days ahead (AC-002)
    [InlineData("2026-11-27", "slotStart", "08:15")] // not one of the day's slot starts
    [InlineData("2026-11-27", "slotStart", "10:00")] // closing time, not a slot
    public async Task Refuses_dates_and_times_customers_are_not_offered(string date, string field, string time = "08:30")
    {
        await Shop.SetWeek(_api, Shop.Week(), Ct);
        var rye = await Shop.AddBread(_api, Ct);

        var response = await Shop.Customer(_api).PostAsJsonAsync(Orders, Shop.Order(rye, date, time), Json.Options, Ct);

        await AssertProblem(response, HttpStatusCode.BadRequest, "ordering.validation", field);
    }

    [Fact]
    public async Task Refuses_a_closed_date()
    {
        await Shop.SetWeek(_api, Shop.Week(), Ct);
        var rye = await Shop.AddBread(_api, Ct);
        var close = await _api.ClientWith(Permissions.AdminSchedule).PostAsJsonAsync(new Uri("/api/admin/closed-dates", UriKind.Relative),
            new ClosedDateInput(Shop.Day("2026-11-30"), "Staff training"), Json.Options, Ct);
        close.EnsureSuccessStatusCode();

        var response = await Shop.Customer(_api).PostAsJsonAsync(Orders, Shop.Order(rye, "2026-11-30"), Json.Options, Ct);

        await AssertProblem(response, HttpStatusCode.Conflict, "ordering.day_closed");
    }

    [Fact]
    public async Task Saves_the_order_with_an_outbox_event_and_tells_the_counter()
    {
        await Shop.SetWeek(_api, Shop.Week(), Ct);
        var rye = await Shop.AddBread(_api, Ct);
        await using var listener = new NpgsqlConnection(postgres.ConnectionString);
        await listener.OpenAsync(Ct);
        string? notified = null;
        listener.Notification += (_, e) => notified = e.Payload;
        await using (var listen = new NpgsqlCommand("LISTEN orders_changed", listener))
        {
            await listen.ExecuteNonQueryAsync(Ct);
        }

        var placed = await Place(Shop.Order(rye, "2026-11-29"));
        await listener.WaitAsync(TimeSpan.FromSeconds(5), Ct);

        Assert.Equal("2026-11-29", notified);
        await using var outbox = new NpgsqlCommand("SELECT type FROM ordering.outbox WHERE payload->>'orderId' = @id AND dispatched_at IS NULL", listener);
        outbox.Parameters.AddWithValue("id", placed.OrderId.ToString());
        Assert.Equal("OrderPlaced", await outbox.ExecuteScalarAsync(Ct));
    }

    [Fact]
    public async Task Customers_see_todays_hours_and_the_cutoff()
    {
        await Shop.SetWeek(_api, Shop.Week(cutoff: new TimeOnly(17, 0)), Ct);

        var schedule = await _api.CreateClient().GetFromJsonAsync<PublicScheduleDto>(new Uri("/api/schedule/public", UriKind.Relative), Json.Options, Ct);

        Assert.Equal(new PublicScheduleDto(new TimeOnly(17, 0), new DayHoursDto(new TimeOnly(8, 0), new TimeOnly(10, 0))), schedule);
    }

    private async Task<PlacedOrderDto> Place(PlaceOrderRequest order)
    {
        var response = await Shop.Customer(_api).PostAsJsonAsync(Orders, order, Json.Options, Ct);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<PlacedOrderDto>(Json.Options, Ct))!;
    }

    private async Task<ConfirmationDto> Confirmation(Guid id, string token) =>
        (await _api.CreateClient().GetFromJsonAsync<ConfirmationDto>(ConfirmationUri(id, token), Json.Options, Ct))!;

    private async Task<SlotDto> Slot(string date, string time) =>
        (await _api.CreateClient().GetFromJsonAsync<SlotDto[]>(new Uri($"/api/slots?date={date}", UriKind.Relative), Json.Options, Ct))!
        .Single(s => s.Start == TimeOnly.Parse(time, System.Globalization.CultureInfo.InvariantCulture));

    private static Uri ConfirmationUri(Guid id, string token) => new($"/api/orders/{id}/confirmation?t={Uri.EscapeDataString(token)}", UriKind.Relative);

    private static async Task AssertProblem(HttpResponseMessage response, HttpStatusCode status, string code, params string[] fields)
    {
        Assert.Equal(status, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(Ct);
        Assert.Equal(code, problem!.Extensions["code"]?.ToString());
        Assert.All(fields, f => Assert.Contains(f, problem.Errors.Keys));
    }

    /// <summary>Records compare lists by reference; this compares the lines by value.</summary>
    private sealed class ConfirmationComparer : IEqualityComparer<ConfirmationDto>
    {
        public bool Equals(ConfirmationDto? x, ConfirmationDto? y) =>
            x is not null && y is not null && x with { Lines = [] } == y with { Lines = [] } && x.Lines.SequenceEqual(y.Lines);

        public int GetHashCode(ConfirmationDto obj) => obj.Code.GetHashCode(StringComparison.Ordinal);
    }

    public void Dispose() => _api.Dispose();
}
