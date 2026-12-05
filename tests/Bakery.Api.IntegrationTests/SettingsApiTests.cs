using System.Net;
using System.Net.Http.Json;
using Bakery.Scheduling;
using Bakery.Settings;
using Bakery.SharedKernel;
using Microsoft.AspNetCore.Mvc;

namespace Bakery.Api.IntegrationTests;

public sealed class SettingsApiTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>, IDisposable
{
    // 12:00 UTC on Tuesday 24 November 2026: 13:00 on the 24th in Amsterdam, 01:00 on the 25th in Auckland.
    private static readonly DateTimeOffset Noon = new(2026, 11, 24, 12, 0, 0, TimeSpan.Zero);
    private static readonly Uri Settings = new("/api/admin/settings", UriKind.Relative);
    private readonly ApiHost _api = new(postgres.ConnectionString, new FixedTime(Noon));
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static SettingsInput Details(string timeZone = "Europe/Amsterdam") => new("Mill Lane Bakery", "Mill Lane 14, Amsterdam",
        "020 555 0134", "orders@example.com", timeZone, "short-weekday-day-month", "12h", "comma-euro",
        "We use your name, email and phone only to prepare and hand over your order.");

    [Fact]
    public async Task Owner_saves_bakery_details_and_customer_pages_get_them_without_the_sender_address()
    {
        var saved = await Owner().PutAsJsonAsync(Settings, Details(), Json.Options, Ct);

        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        Assert.Equal(Details().SenderEmail, (await Owner().GetFromJsonAsync<SettingsDto>(Settings, Json.Options, Ct))!.SenderEmail);
        var json = await _api.CreateClient().GetStringAsync(new Uri("/api/settings/public", UriKind.Relative), Ct);
        Assert.DoesNotContain("orders@example.com", json, StringComparison.Ordinal);
        var shown = await _api.CreateClient().GetFromJsonAsync<PublicSettingsDto>(new Uri("/api/settings/public", UriKind.Relative), Json.Options, Ct);
        Assert.Equal(new PublicSettingsDto("Mill Lane Bakery", "Mill Lane 14, Amsterdam", "020 555 0134", "Europe/Amsterdam",
            "short-weekday-day-month", "12h", "comma-euro", Details().PrivacyNotice), shown);
    }

    [Fact]
    public async Task Slot_dates_follow_the_bakery_time_zone()
    {
        await Owner().PutAsJsonAsync(Settings, Details("Pacific/Auckland"), Json.Options, Ct);

        try
        {
            // In Auckland it is already the 25th, so the 24th is in the past and the 2nd of December is 7 days ahead.
            var past = await _api.CreateClient().GetAsync(new Uri("/api/slots?date=2026-11-24", UriKind.Relative), Ct);
            var lastDay = await _api.CreateClient().GetAsync(new Uri("/api/slots?date=2026-12-02", UriKind.Relative), Ct);

            Assert.Equal(HttpStatusCode.BadRequest, past.StatusCode);
            Assert.Equal(HttpStatusCode.OK, lastDay.StatusCode);
        }
        finally
        {
            // The class shares one database: put the zone back even when an assert fails.
            await Owner().PutAsJsonAsync(Settings, Details(), Json.Options, Ct);
        }
    }

    [Fact]
    public async Task Rejects_details_outside_the_rules_per_field()
    {
        var input = Details() with { BakeryName = "", SenderEmail = "orders@", TimeZone = "Mars/Olympus", PriceFormat = "dollar" };

        var response = await Owner().PutAsJsonAsync(Settings, input, Json.Options, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(Ct);
        Assert.Equal("settings.validation", problem!.Extensions["code"]?.ToString());
        Assert.Equal(["bakeryName", "priceFormat", "senderEmail", "timeZone"], problem.Errors.Keys.Order());
    }

    [Fact]
    public async Task Only_the_owner_changes_bakery_details()
    {
        var schedule = _api.ClientWith(Permissions.AdminSchedule);
        var shop = _api.ClientWith(Permissions.CounterRead, Permissions.CounterWrite);

        Assert.Equal(HttpStatusCode.Forbidden, (await schedule.PutAsJsonAsync(Settings, Details(), Json.Options, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await shop.GetAsync(Settings, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _api.CreateClient().GetAsync(Settings, Ct)).StatusCode);
    }

    private HttpClient Owner() => _api.ClientWith(Permissions.AdminSettings);

    public void Dispose() => _api.Dispose();
}
