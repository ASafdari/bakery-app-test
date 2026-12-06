using System.Net.Http.Json;
using Bakery.Scheduling;
using Bakery.Settings;
using Bakery.SharedKernel;

namespace Bakery.Api.IntegrationTests;

/// <summary>What the migrations seed before the owner saves anything (design: Slice 2 rules). Never changes the data.</summary>
public sealed class FreshInstallTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>, IDisposable
{
    private readonly ApiHost _api = new(postgres.ConnectionString, new FixedTime(new(2026, 11, 24, 9, 0, 0, TimeSpan.Zero)));
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Starts_closed_every_day_with_thirty_minute_slots_for_fifteen_and_an_1800_cutoff()
    {
        var schedule = await _api.ClientWith(Permissions.AdminSchedule)
            .GetFromJsonAsync<ScheduleDto>(new Uri("/api/admin/schedule", UriKind.Relative), Json.Options, Ct);

        Assert.All(schedule!.Week, d => Assert.Equal((null, null), (d.Opens, d.Closes)));
        Assert.Equal(7, schedule.Week.Count);
        Assert.Equal((30, 15, new TimeOnly(18, 0)), (schedule.SlotMinutes, schedule.CapacityPerSlot, schedule.CutoffDayBefore));
        Assert.Empty((await _api.CreateClient().GetFromJsonAsync<SlotDto[]>(new Uri("/api/slots?date=2026-11-25", UriKind.Relative), Json.Options, Ct))!);
    }

    [Fact]
    public async Task Starts_with_a_placeholder_name_amsterdam_time_and_the_default_formats()
    {
        var settings = await _api.ClientWith(Permissions.AdminSettings)
            .GetFromJsonAsync<SettingsDto>(new Uri("/api/admin/settings", UriKind.Relative), Json.Options, Ct);

        Assert.Equal(new SettingsDto("Bakery", "", "", "", "Europe/Amsterdam", "weekday-day-month", "24h", "euro-dot", ""), settings);
    }

    public void Dispose() => _api.Dispose();
}
