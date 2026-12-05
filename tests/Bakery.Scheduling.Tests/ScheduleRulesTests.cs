using Bakery.Scheduling;
using Bakery.SharedKernel;

namespace Bakery.Scheduling.Tests;

public class ScheduleRulesTests
{
    private static readonly TimeOnly Cutoff = new(18, 0);

    private static IReadOnlyList<DayHours> Week(DayHours? change = null) =>
        [.. Enum.GetValues<DayOfWeek>().Select(d => change is not null && change.Day == d
            ? change
            : new DayHours(d, new TimeOnly(7, 0), new TimeOnly(14, 0)))];

    [Theory]
    [InlineData(15)]
    [InlineData(20)]
    [InlineData(30)]
    [InlineData(60)]
    public void Accepts_the_four_slot_lengths(int minutes)
    {
        Assert.True(ScheduleRules.Validate(new ScheduleInput(Week(), minutes, 15, Cutoff)).IsSuccess);
    }

    [Fact]
    public void Accepts_a_day_closed_all_day()
    {
        var input = new ScheduleInput(Week(new DayHours(DayOfWeek.Sunday, null, null)), 30, 15, Cutoff);

        Assert.True(ScheduleRules.Validate(input).IsSuccess);
    }

    [Theory]
    [InlineData(45, 15, "slotMinutes")]
    [InlineData(30, 0, "capacityPerSlot")]
    [InlineData(30, 1000, "capacityPerSlot")]
    public void Rejects_slot_lengths_and_capacities_outside_the_rules(int minutes, int capacity, string field)
    {
        var result = ScheduleRules.Validate(new ScheduleInput(Week(), minutes, capacity, Cutoff));

        AssertInvalid(result, field);
    }

    [Theory]
    [InlineData(14, 0, 7, 0)] // closes before it opens
    [InlineData(7, 0, 7, 0)] // opens and closes at the same time
    [InlineData(7, 0, 7, 20)] // shorter than one 30-minute slot
    public void Rejects_hours_without_room_for_a_slot(int openH, int openM, int closeH, int closeM)
    {
        var day = new DayHours(DayOfWeek.Monday, new TimeOnly(openH, openM), new TimeOnly(closeH, closeM));

        AssertInvalid(ScheduleRules.Validate(new ScheduleInput(Week(day), 30, 15, Cutoff)), "week.monday");
    }

    [Fact]
    public void Rejects_a_day_with_only_an_opening_time()
    {
        var day = new DayHours(DayOfWeek.Friday, new TimeOnly(7, 0), null);

        AssertInvalid(ScheduleRules.Validate(new ScheduleInput(Week(day), 30, 15, Cutoff)), "week.friday");
    }

    [Fact]
    public void Rejects_a_week_without_each_day_exactly_once()
    {
        var sixDays = Week().Where(d => d.Day != DayOfWeek.Sunday).ToList();
        var twoMondays = Week().Append(new DayHours(DayOfWeek.Monday, null, null)).ToList();

        AssertInvalid(ScheduleRules.Validate(new ScheduleInput(sixDays, 30, 15, Cutoff)), "week");
        AssertInvalid(ScheduleRules.Validate(new ScheduleInput(twoMondays, 30, 15, Cutoff)), "week");
    }

    [Fact]
    public void Rejects_a_week_with_a_day_that_does_not_exist()
    {
        var week = Week().Where(d => d.Day != DayOfWeek.Sunday).Append(new DayHours((DayOfWeek)9, null, null)).ToList();

        AssertInvalid(ScheduleRules.Validate(new ScheduleInput(week, 30, 15, Cutoff)), "week");
    }

    [Theory]
    [InlineData(30, 0)] // opens 07:00:30
    [InlineData(0, 30)] // closes 14:00:30
    public void Rejects_times_that_are_not_whole_minutes(int openSeconds, int closeSeconds)
    {
        var day = new DayHours(DayOfWeek.Monday, new TimeOnly(7, 0, openSeconds), new TimeOnly(14, 0, closeSeconds));

        AssertInvalid(ScheduleRules.Validate(new ScheduleInput(Week(day), 30, 15, Cutoff)), "week.monday");
    }

    private static void AssertInvalid<T>(Result<T> result, string field)
    {
        Assert.False(result.IsSuccess);
        Assert.Equal("scheduling.validation", result.Error!.Code);
        Assert.Contains(field, result.Error.Fields!.Keys);
    }
}
