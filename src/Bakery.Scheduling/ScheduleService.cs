using Bakery.Settings;
using Bakery.SharedKernel;
using Microsoft.EntityFrameworkCore;

namespace Bakery.Scheduling;

/// <summary>The Scheduling module's public API: hours and slots (AC-021), closed dates (AC-024) and slot plans for Ordering.</summary>
public sealed class ScheduleService(SchedulingDbContext db, SettingsService settings)
{
    public async Task<ScheduleDto> GetAsync(CancellationToken ct)
    {
        var config = await Config(db.Config.AsNoTracking(), ct);
        var week = await db.WeekHours.AsNoTracking().ToListAsync(ct);
        return new ScheduleDto(
            [.. week.OrderBy(d => MondayFirst(d.Day)).Select(d => new DayHours(d.Day, d.Opens, d.Closes))],
            config.SlotMinutes, config.CapacityPerSlot, config.CutoffDayBefore);
    }

    /// <summary>Saves the week and slot settings. A lower capacity never cancels orders (AC-022): it only limits new ones.</summary>
    public async Task<Result<ScheduleDto>> SaveAsync(ScheduleInput input, CancellationToken ct)
    {
        var validation = ScheduleRules.Validate(input);
        if (validation.Value is not { } valid)
        {
            return Result<ScheduleDto>.Fail(validation.Error!); // no Value means Validate returned Fail
        }

        var config = await Config(db.Config, ct);
        config.SlotMinutes = valid.SlotMinutes;
        config.CapacityPerSlot = valid.CapacityPerSlot;
        config.CutoffDayBefore = valid.CutoffDayBefore;
        var rows = await db.WeekHours.ToDictionaryAsync(d => d.Day, ct);
        foreach (var day in valid.Week)
        {
            rows[day.Day].Opens = day.Opens;
            rows[day.Day].Closes = day.Closes;
        }

        await db.SaveChangesAsync(ct);
        return Result<ScheduleDto>.Ok(await GetAsync(ct));
    }

    /// <summary>Closed dates from today on, earliest first.</summary>
    public async Task<IReadOnlyList<ClosedDateDto>> ListClosedDatesAsync(CancellationToken ct)
    {
        var today = (await settings.GetClockAsync(ct)).Today;
        return await db.ClosedDates.AsNoTracking()
            .Where(d => d.Date >= today)
            .OrderBy(d => d.Date)
            .Select(d => new ClosedDateDto(d.Date, d.Note))
            .ToListAsync(ct);
    }

    /// <summary>Closes a date (AC-024); closing it again only changes the note. Orders already placed stay reserved.</summary>
    public async Task<Result<ClosedDateDto>> CloseDateAsync(DateOnly date, string? note, CancellationToken ct)
    {
        var today = (await settings.GetClockAsync(ct)).Today;
        var validation = ScheduleRules.ValidateClosedDate(new ClosedDateInput(date, note), today);
        if (validation.Value is not { } valid)
        {
            return Result<ClosedDateDto>.Fail(validation.Error!); // no Value means Validate returned Fail
        }

        var row = await db.ClosedDates.FirstOrDefaultAsync(d => d.Date == valid.Date, ct);
        if (row is null)
        {
            db.ClosedDates.Add(new ClosedDateRow { Date = valid.Date, Note = valid.Note });
        }
        else
        {
            row.Note = valid.Note;
        }

        await db.SaveChangesAsync(ct);
        return Result<ClosedDateDto>.Ok(new ClosedDateDto(valid.Date, valid.Note));
    }

    /// <summary>Reopens a date. Reopening a date that isn't closed changes nothing.</summary>
    public async Task ReopenDateAsync(DateOnly date, CancellationToken ct) =>
        await db.ClosedDates.Where(d => d.Date == date).ExecuteDeleteAsync(ct);

    /// <summary>The date's slot starts and capacity, and whether it is closed or past its cutoff, in the bakery's time zone.</summary>
    public async Task<SlotPlan> GetSlotPlanAsync(DateOnly date, CancellationToken ct)
    {
        var clock = await settings.GetClockAsync(ct);
        var config = await Config(db.Config.AsNoTracking(), ct);
        var hours = await db.WeekHours.AsNoTracking().SingleAsync(d => d.Day == date.DayOfWeek, ct);
        var closedDate = await db.ClosedDates.AnyAsync(d => d.Date == date, ct);
        var starts = hours is { Opens: { } opens, Closes: { } closes }
            ? SlotStarts.For(opens, closes, config.SlotMinutes)
            : [];
        return new SlotPlan(date, closedDate || starts.Count == 0,
            !BookingWindow.IsBookable(date, clock.Now, clock.Zone, config.CutoffDayBefore), config.CapacityPerSlot, starts);
    }

    /// <summary>The cutoff and today's opening hours (none on a closed weekday or closed date), for the order page.</summary>
    public async Task<PublicScheduleDto> GetPublicAsync(CancellationToken ct)
    {
        var today = (await settings.GetClockAsync(ct)).Today;
        var config = await Config(db.Config.AsNoTracking(), ct);
        var hours = await db.WeekHours.AsNoTracking().SingleAsync(d => d.Day == today.DayOfWeek, ct);
        var closedDate = await db.ClosedDates.AnyAsync(d => d.Date == today, ct);
        var todayHours = !closedDate && hours is { Opens: { } opens, Closes: { } closes } ? new DayHoursDto(opens, closes) : null;
        return new PublicScheduleDto(config.CutoffDayBefore, todayHours);
    }

    /// <summary>Today in the bakery's time zone, for checking the booking window.</summary>
    internal async Task<DateOnly> TodayAsync(CancellationToken ct) => (await settings.GetClockAsync(ct)).Today;

    private static int MondayFirst(DayOfWeek day) => ((int)day + 6) % 7;

    // The migration seeds the row; without it the database wasn't migrated, which is a deploy fault.
    private static Task<ScheduleConfigRow> Config(IQueryable<ScheduleConfigRow> rows, CancellationToken ct) =>
        rows.SingleAsync(c => c.Id == ScheduleConfigRow.SingletonId, ct);
}
