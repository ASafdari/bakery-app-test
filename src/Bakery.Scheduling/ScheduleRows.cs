namespace Bakery.Scheduling;

/// <summary>One row of <c>scheduling.week_hours</c>; both times null means closed all day.</summary>
internal sealed class WeekHoursRow
{
    public DayOfWeek Day { get; init; }
    public TimeOnly? Opens { get; set; }
    public TimeOnly? Closes { get; set; }
}

/// <summary>The single row of <c>scheduling.config</c> (id = 1), seeded by the migration.</summary>
internal sealed class ScheduleConfigRow
{
    public const short SingletonId = 1;

    public short Id { get; init; }
    public int SlotMinutes { get; set; }
    public int CapacityPerSlot { get; set; }
    public TimeOnly CutoffDayBefore { get; set; }
}

/// <summary>A date the owner closed (AC-024).</summary>
internal sealed class ClosedDateRow
{
    public DateOnly Date { get; init; }
    public string? Note { get; set; }
}
