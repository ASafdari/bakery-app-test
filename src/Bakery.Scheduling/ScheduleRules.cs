using System.Globalization;
using Bakery.SharedKernel;

namespace Bakery.Scheduling;

/// <summary>Checks the owner's hours, slots and closed dates (AC-021, AC-024). Rules: design, Slice 2.</summary>
internal static class ScheduleRules
{
    public static readonly IReadOnlyList<int> SlotLengths = [15, 20, 30, 60];
    public const int MaxCapacity = 999;
    public const int NoteMaxLength = 100;

    public static Result<ScheduleInput> Validate(ScheduleInput input)
    {
        var fields = new Dictionary<string, string[]>();
        if (!SlotLengths.Contains(input.SlotMinutes))
        {
            fields["slotMinutes"] = ["Choose 15, 20, 30 or 60 minutes."];
        }

        if (input.CapacityPerSlot is < 1 or > MaxCapacity)
        {
            fields["capacityPerSlot"] = [$"Enter a number from 1 to {MaxCapacity}."];
        }

        var week = input.Week ?? [];
        if (week.Count != 7 || week.Any(d => !Enum.IsDefined(d.Day)) || week.Select(d => d.Day).Distinct().Count() != 7)
        {
            fields["week"] = ["Give hours for each day of the week once."];
        }
        else
        {
            foreach (var day in week)
            {
                if (DayError(day, input.SlotMinutes) is { } message)
                {
                    fields[FieldFor(day.Day)] = [message];
                }
            }
        }

        return fields.Count > 0
            ? Result<ScheduleInput>.Fail(Invalid(fields))
            : Result<ScheduleInput>.Ok(input);
    }

    public static Result<ClosedDateInput> ValidateClosedDate(ClosedDateInput input, DateOnly today)
    {
        var fields = new Dictionary<string, string[]>();
        var note = string.IsNullOrWhiteSpace(input.Note) ? null : input.Note.Trim();
        if (input.Date < today)
        {
            fields["date"] = ["Choose today or a later date."];
        }

        if (note is { Length: > NoteMaxLength })
        {
            fields["note"] = [$"Use {NoteMaxLength} characters or fewer."];
        }

        return fields.Count > 0
            ? Result<ClosedDateInput>.Fail(Invalid(fields))
            : Result<ClosedDateInput>.Ok(input with { Note = note });
    }

    /// <summary>The field key for a weekday's hours, such as <c>week.monday</c>.</summary>
    public static string FieldFor(DayOfWeek day) => "week." + day.ToString().ToLowerInvariant();

    private static string? DayError(DayHours day, int slotMinutes) => (day.Opens, day.Closes) switch
    {
        (null, null) => null,
        (null, _) or (_, null) => "Enter both an opening and a closing time, or mark the day closed.",
        // Slots start on whole minutes from opening, so seconds would put the first slot before opening.
        var (opens, closes) when !IsWholeMinute(opens.Value) || !IsWholeMinute(closes.Value) =>
            "Enter times in hours and minutes, like 07:30.",
        var (opens, closes) when opens >= closes => "Closing time must be after opening time.",
        var (opens, closes) when (closes.Value - opens.Value).TotalMinutes < slotMinutes =>
            string.Create(CultureInfo.InvariantCulture, $"Leave at least one {slotMinutes}-minute slot between opening and closing."),
        _ => null,
    };

    private static bool IsWholeMinute(TimeOnly time) => time.Ticks % TimeSpan.TicksPerMinute == 0;

    private static Error Invalid(Dictionary<string, string[]> fields) =>
        new("scheduling.validation", "Check the highlighted fields.", ErrorKind.Validation, fields);
}
