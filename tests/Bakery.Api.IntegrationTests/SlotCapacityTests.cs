using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using Bakery.Ordering;
using Bakery.Scheduling;
using Microsoft.AspNetCore.Mvc;

namespace Bakery.Api.IntegrationTests;

public sealed class SlotCapacityTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>, IDisposable
{
    private static readonly Uri Orders = new("/api/orders", UriKind.Relative);
    private readonly ApiHost _api = new(postgres.ConnectionString, new FixedTime(Shop.Morning));
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Slots_count_down_as_orders_come_in_and_show_full_when_taken()
    {
        await Shop.SetWeek(_api, Shop.Week(capacity: 2), Ct);
        var rye = await Shop.AddBread(_api, Ct);

        await Place(Shop.Order(rye, "2026-11-25", "08:00"), "203.0.113.1");
        Assert.Equal((1, SlotState.Open), await Slot("2026-11-25", "08:00"));
        await Place(Shop.Order(rye, "2026-11-25", "08:00"), "203.0.113.2");

        Assert.Equal((0, SlotState.Full), await Slot("2026-11-25", "08:00"));
        Assert.Equal((2, SlotState.Open), await Slot("2026-11-25", "08:30"));
    }

    [Fact]
    public async Task Twenty_customers_racing_for_the_last_place_get_exactly_one_order()
    {
        await Shop.SetWeek(_api, Shop.Week(capacity: 1), Ct);
        var rye = await Shop.AddBread(_api, Ct);

        var responses = await Task.WhenAll(Enumerable.Range(1, 20).Select(i =>
            Shop.Customer(_api, $"198.51.100.{i}").PostAsJsonAsync(Orders, Shop.Order(rye, "2026-11-26", "09:00"), Json.Options, Ct)));

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Created);
        var refused = responses.Where(r => r.StatusCode != HttpStatusCode.Created).ToList();
        Assert.Equal(19, refused.Count);
        foreach (var response in refused)
        {
            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
            Assert.Equal("ordering.slot_full", (await response.Content.ReadFromJsonAsync<ProblemDetails>(Ct))!.Extensions["code"]?.ToString());
        }
    }

    [Fact]
    public async Task Lowering_capacity_keeps_existing_orders_and_takes_no_more_until_below_it()
    {
        await Shop.SetWeek(_api, Shop.Week(capacity: 3), Ct);
        var rye = await Shop.AddBread(_api, Ct);
        var first = await Place(Shop.Order(rye, "2026-11-27", "08:00"), "203.0.113.1");
        await Place(Shop.Order(rye, "2026-11-27", "08:00"), "203.0.113.2");

        await Shop.SetWeek(_api, Shop.Week(capacity: 1), Ct);

        var confirmation = await _api.CreateClient().GetFromJsonAsync<ConfirmationDto>(
            new Uri($"/api/orders/{first.OrderId}/confirmation?t={first.ConfirmationToken}", UriKind.Relative), Json.Options, Ct);
        Assert.Equal(OrderStatus.Reserved, confirmation!.Status);
        Assert.Equal((0, SlotState.Full), await Slot("2026-11-27", "08:00"));
        var another = await Shop.Customer(_api, "203.0.113.3").PostAsJsonAsync(Orders, Shop.Order(rye, "2026-11-27", "08:00"), Json.Options, Ct);
        Assert.Equal(HttpStatusCode.Conflict, another.StatusCode);
    }

    private async Task<PlacedOrderDto> Place(PlaceOrderRequest order, string address)
    {
        var response = await Shop.Customer(_api, address).PostAsJsonAsync(Orders, order, Json.Options, Ct);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<PlacedOrderDto>(Json.Options, Ct))!;
    }

    private async Task<(int Remaining, SlotState State)> Slot(string date, string time)
    {
        var slot = (await _api.CreateClient().GetFromJsonAsync<SlotDto[]>(new Uri($"/api/slots?date={date}", UriKind.Relative), Json.Options, Ct))!
            .Single(s => s.Start == TimeOnly.ParseExact(time, "HH:mm", CultureInfo.InvariantCulture));
        return (slot.Remaining, slot.State);
    }

    public void Dispose() => _api.Dispose();
}
