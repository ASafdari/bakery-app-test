using System.Net;
using System.Net.Http.Json;
using Bakery.Settings;
using Bakery.SharedKernel;
using Microsoft.AspNetCore.Mvc;
using Npgsql;

namespace Bakery.Api.IntegrationTests;

/// <summary>AC-028: the time zone can't change while reserved orders exist after today.</summary>
public sealed class TimeZoneLockTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>, IDisposable
{
    private static readonly Uri Settings = new("/api/admin/settings", UriKind.Relative);
    private readonly ApiHost _api = new(postgres.ConnectionString, new FixedTime(Shop.Morning));
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static SettingsInput Details(string name = "Mill Lane Bakery", string timeZone = "Europe/Amsterdam") =>
        new(name, "Mill Lane 14", "020 555 0134", "orders@example.com", timeZone, "weekday-day-month", "24h", "euro-dot", "");

    [Fact]
    public async Task Refuses_a_time_zone_change_while_future_orders_exist_and_saves_nothing()
    {
        await PlaceTwoOrders();
        var before = await Owner().GetFromJsonAsync<SettingsDto>(Settings, Json.Options, Ct);

        var response = await Owner().PutAsJsonAsync(Settings, Details("Renamed Bakery", "Europe/London"), Json.Options, Ct);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(Ct);
        Assert.Equal("settings.time_zone_locked", problem!.Extensions["code"]?.ToString());
        Assert.StartsWith($"{await FutureReservedOrders()} reserved orders are after today.", problem.Detail, StringComparison.Ordinal);
        Assert.Equal(before, await Owner().GetFromJsonAsync<SettingsDto>(Settings, Json.Options, Ct));
    }

    [Fact]
    public async Task Saves_other_details_while_future_orders_exist()
    {
        await PlaceTwoOrders();

        var response = await Owner().PutAsJsonAsync(Settings, Details("Mill Lane Bakery"), Json.Options, Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Allows_a_time_zone_change_once_every_order_is_in_the_past()
    {
        await PlaceTwoOrders();
        using var later = new ApiHost(postgres.ConnectionString, new FixedTime(Shop.Morning.AddDays(30)));

        var response = await later.ClientWith(Permissions.AdminSettings).PutAsJsonAsync(Settings, Details(timeZone: "Europe/London"), Json.Options, Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        // The database is shared by this class's tests: put the zone back, and fail loudly if that doesn't work.
        var reset = await later.ClientWith(Permissions.AdminSettings).PutAsJsonAsync(Settings, Details(), Json.Options, Ct);
        reset.EnsureSuccessStatusCode();
    }

    private async Task PlaceTwoOrders()
    {
        await Shop.SetWeek(_api, Shop.Week(), Ct);
        var rye = await Shop.AddBread(_api, Ct);
        foreach (var date in new[] { "2026-11-25", "2026-11-30" })
        {
            var placed = await Shop.Customer(_api).PostAsJsonAsync(new Uri("/api/orders", UriKind.Relative), Shop.Order(rye, date), Json.Options, Ct);
            placed.EnsureSuccessStatusCode();
        }
    }

    /// <summary>Counted straight from the table, since the class's tests share one database.</summary>
    private async Task<long> FutureReservedOrders()
    {
        await using var connection = new NpgsqlConnection(postgres.ConnectionString);
        await connection.OpenAsync(Ct);
        await using var count = new NpgsqlCommand("SELECT count(*) FROM ordering.orders WHERE pickup_date > '2026-11-24' AND status = 'reserved'", connection);
        return (long)(await count.ExecuteScalarAsync(Ct))!;
    }

    private HttpClient Owner() => _api.ClientWith(Permissions.AdminSettings);

    public void Dispose() => _api.Dispose();
}
