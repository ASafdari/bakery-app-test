namespace Bakery.Scheduling;

public sealed record ScheduleInput(IReadOnlyList<DayHours> Week, int SlotMinutes, int CapacityPerSlot, TimeOnly CutoffDayBefore);

/// <summary>One weekday's hours; both null means closed all day.</summary>
public sealed record DayHours(DayOfWeek Day, TimeOnly? Opens, TimeOnly? Closes);

/// <summary>The owner's opening hours and slot settings (AC-021), week starting Monday.</summary>
public sealed record ScheduleDto(IReadOnlyList<DayHours> Week, int SlotMinutes, int CapacityPerSlot, TimeOnly CutoffDayBefore);

public enum SlotState { Open, Full, Closed, TooLate }

public sealed record SlotDto(TimeOnly Start, int Remaining, SlotState State);

public sealed record SlotPlan(DateOnly Date, bool Closed, bool TooLate, int Capacity, IReadOnlyList<TimeOnly> Starts);

public sealed record ClosedDateInput(DateOnly Date, string? Note);

public sealed record ClosedDateDto(DateOnly Date, string? Note);

/// <summary>What the order page shows besides slots: today's hours in its header and the cutoff for cancelling.</summary>
public sealed record PublicScheduleDto(TimeOnly CutoffDayBefore, DayHoursDto? Today);

public sealed record DayHoursDto(TimeOnly Opens, TimeOnly Closes);
