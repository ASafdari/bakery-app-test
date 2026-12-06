using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Bakery.Scheduling;
using Bakery.SharedKernel;
using Microsoft.AspNetCore.Mvc;

namespace Bakery.Api.IntegrationTests;

public sealed class SchedulingApiTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>, IDisposable
{
    // Tuesday 24 November 2026, 10:00 in Amsterdam, the seeded time zone.
    private static readonly DateTimeOffset Morning = new(2026, 11, 24, 9, 0, 0, TimeSpan.Zero);
    private static readonly Uri Schedule = new("/api/admin/schedule", UriKind.Relative);
    private static readonly Uri ClosedDates = new("/api/admin/closed-dates", UriKind.Relative);
    private readonly ApiHost _api = new(postgres.ConnectionString, new FixedTime(Morning));
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static ScheduleInput Week(int slotMinutes = 30, int capacity = 15, TimeOnly? cutoff = null) => new(
        [.. Enum.GetValues<DayOfWeek>().Select(d => d == DayOfWeek.Sunday
            ? new DayHours(d, null, null)
            : new DayHours(d, new TimeOnly(7, 0), new TimeOnly(9, 0)))],
        slotMinutes, capacity, cutoff ?? new TimeOnly(18, 0));

    [Fact]
    public async Task Owner_sets_hours_and_customers_see_matching_slots()
    {
        await SaveSchedule(Week(slotMinutes: 30, capacity: 12));

        var slots = await Slots(_api.CreateClient(), "2026-11-25");

        Assert.Equal(
            [new(new(7, 0), 12, SlotState.Open), new(new(7, 30), 12, SlotState.Open),
             new(new(8, 0), 12, SlotState.Open), new(new(8, 30), 12, SlotState.Open)],
            slots);
    }

    [Fact]
    public async Task Owner_reads_back_the_saved_week_starting_monday()
    {
        var input = Week(slotMinutes: 20, capacity: 9, cutoff: new TimeOnly(17, 30));
        await SaveSchedule(input);

        var saved = await Owner().GetFromJsonAsync<ScheduleDto>(Schedule, Json.Options, Ct);

        Assert.Equal(DayOfWeek.Monday, saved!.Week[0].Day);
        Assert.Equal(DayOfWeek.Sunday, saved.Week[6].Day);
        Assert.Equal(input.Week.OrderBy(d => ((int)d.Day + 6) % 7), saved.Week);
        Assert.Equal((20, 9, new TimeOnly(17, 30)), (saved.SlotMinutes, saved.CapacityPerSlot, saved.CutoffDayBefore));
    }

    [Fact]
    public async Task A_closed_weekday_offers_no_slots()
    {
        await SaveSchedule(Week());

        Assert.Empty(await Slots(_api.CreateClient(), "2026-11-29")); // Sunday
    }

    [Fact]
    public async Task After_the_cutoff_tomorrows_slots_are_too_late()
    {
        await SaveSchedule(Week(cutoff: new TimeOnly(9, 30))); // 09:30 today has passed at 10:00

        var slots = await Slots(_api.CreateClient(), "2026-11-25");

        Assert.NotEmpty(slots);
        Assert.All(slots, s => Assert.Equal(SlotState.TooLate, s.State));
        Assert.All(Some(await Slots(_api.CreateClient(), "2026-11-26")), s => Assert.Equal(SlotState.Open, s.State));
    }

    [Fact]
    public async Task Owner_closes_a_date_and_it_offers_no_slots_until_reopened()
    {
        await SaveSchedule(Week());
        var owner = Owner();

        var closed = await owner.PostAsJsonAsync(ClosedDates, new ClosedDateInput(new DateOnly(2026, 11, 27), " Staff training "), Json.Options, Ct);

        Assert.Equal(HttpStatusCode.OK, closed.StatusCode);
        Assert.All(Some(await Slots(_api.CreateClient(), "2026-11-27")), s => Assert.Equal(SlotState.Closed, s.State));
        var list = await owner.GetFromJsonAsync<ClosedDateDto[]>(ClosedDates, Json.Options, Ct);
        Assert.Contains(new ClosedDateDto(new DateOnly(2026, 11, 27), "Staff training"), list!);

        var reopened = await owner.DeleteAsync(new Uri($"{ClosedDates}/2026-11-27", UriKind.Relative), Ct);

        Assert.Equal(HttpStatusCode.NoContent, reopened.StatusCode);
        Assert.All(Some(await Slots(_api.CreateClient(), "2026-11-27")), s => Assert.Equal(SlotState.Open, s.State));
    }

    [Fact]
    public async Task Closed_dates_list_only_today_and_later_in_date_order()
    {
        // Close the 22nd while it was still ahead (on the 20th); on the 24th it is past and drops off the list.
        using (var earlier = new ApiHost(postgres.ConnectionString, new FixedTime(Morning.AddDays(-4))))
        {
            var past = await earlier.ClientWith(Permissions.AdminSchedule)
                .PostAsJsonAsync(ClosedDates, new ClosedDateInput(new DateOnly(2026, 11, 22), null), Json.Options, Ct);
            past.EnsureSuccessStatusCode();
        }

        var owner = Owner();
        await owner.PostAsJsonAsync(ClosedDates, new ClosedDateInput(new DateOnly(2026, 12, 26), null), Json.Options, Ct);
        await owner.PostAsJsonAsync(ClosedDates, new ClosedDateInput(new DateOnly(2026, 12, 25), "Christmas Day"), Json.Options, Ct);

        var list = await owner.GetFromJsonAsync<ClosedDateDto[]>(ClosedDates, Json.Options, Ct);

        var dates = list!.Select(d => d.Date).ToList();
        Assert.DoesNotContain(new DateOnly(2026, 11, 22), dates);
        Assert.Contains(new DateOnly(2026, 12, 25), dates);
        Assert.Equal(dates.Order(), dates);
    }

    [Fact]
    public async Task Refuses_a_weekday_sent_as_a_number()
    {
        var body = JsonSerializer.SerializeToNode(Week(), Json.Options)!;
        body["week"]![0]!["day"] = 9; // the contract lists day names only

        var response = await Owner().PutAsJsonAsync(Schedule, body, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Refuses_to_close_a_date_in_the_past()
    {
        var response = await Owner().PostAsJsonAsync(ClosedDates, new ClosedDateInput(new DateOnly(2026, 11, 23), null), Json.Options, Ct);

        await AssertInvalid(response, "date");
    }

    [Fact]
    public async Task Rejects_hours_and_slots_outside_the_rules()
    {
        var input = Week(slotMinutes: 45, capacity: 0) with
        {
            Week = [.. Week().Week.Select(d => d.Day == DayOfWeek.Monday ? d with { Closes = new TimeOnly(6, 0) } : d)],
        };

        var response = await Owner().PutAsJsonAsync(Schedule, input, Json.Options, Ct);

        await AssertInvalid(response, "slotMinutes", "capacityPerSlot", "week.monday");
    }

    [Fact]
    public async Task Refuses_slots_for_dates_outside_the_seven_day_window()
    {
        var response = await _api.CreateClient().GetAsync(new Uri("/api/slots?date=2026-12-02", UriKind.Relative), Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(Ct);
        Assert.Equal("scheduling.out_of_window", problem!.Extensions["code"]?.ToString());
    }

    [Fact]
    public async Task Only_the_owner_manages_hours_and_closed_dates()
    {
        var bread = _api.ClientWith(Permissions.AdminCatalog);
        var shop = _api.ClientWith(Permissions.CounterRead, Permissions.CounterWrite);

        Assert.Equal(HttpStatusCode.Forbidden, (await bread.PutAsJsonAsync(Schedule, Week(), Json.Options, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await shop.GetAsync(Schedule, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await shop.PostAsJsonAsync(ClosedDates, new ClosedDateInput(new DateOnly(2026, 12, 1), null), Json.Options, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await shop.DeleteAsync(new Uri($"{ClosedDates}/2026-12-01", UriKind.Relative), Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _api.CreateClient().GetAsync(ClosedDates, Ct)).StatusCode);
    }

    private HttpClient Owner() => _api.ClientWith(Permissions.AdminSchedule);

    private async Task SaveSchedule(ScheduleInput input)
    {
        var response = await Owner().PutAsJsonAsync(Schedule, input, Json.Options, Ct);
        response.EnsureSuccessStatusCode();
    }

    /// <summary>Fails on an empty list, so an <c>Assert.All</c> over it can't pass vacuously.</summary>
    private static SlotDto[] Some(SlotDto[] slots)
    {
        Assert.NotEmpty(slots);
        return slots;
    }

    private static async Task<SlotDto[]> Slots(HttpClient client, string date) =>
        (await client.GetFromJsonAsync<SlotDto[]>(new Uri($"/api/slots?date={date}", UriKind.Relative), Json.Options, Ct))!;

    private static async Task AssertInvalid(HttpResponseMessage response, params string[] fields)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(Ct);
        Assert.Equal("scheduling.validation", problem!.Extensions["code"]?.ToString());
        Assert.All(fields, f => Assert.Contains(f, problem.Errors.Keys));
    }

    public void Dispose() => _api.Dispose();
}
