using Bakery.Scheduling;

namespace Bakery.Scheduling.Tests;

public class SlotStartsTests
{
    [Fact]
    public void Starts_at_opening_and_steps_by_the_slot_length_until_the_last_slot_ends_by_closing()
    {
        var starts = SlotStarts.For(new TimeOnly(8, 0), new TimeOnly(10, 0), 30);

        Assert.Equal([new(8, 0), new(8, 30), new(9, 0), new(9, 30)], starts);
    }

    [Fact]
    public void Leaves_out_a_slot_that_would_end_after_closing()
    {
        var starts = SlotStarts.For(new TimeOnly(7, 0), new TimeOnly(8, 10), 20);

        Assert.Equal([new(7, 0), new(7, 20), new(7, 40)], starts);
    }

    [Fact]
    public void Can_run_until_midnight()
    {
        var starts = SlotStarts.For(new TimeOnly(23, 0), new TimeOnly(23, 59), 15);

        Assert.Equal([new(23, 0), new(23, 15), new(23, 30)], starts);
    }
}
