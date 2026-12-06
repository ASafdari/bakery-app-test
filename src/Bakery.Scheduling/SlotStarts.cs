namespace Bakery.Scheduling;

/// <summary>Slot start times: from opening, one every slot length, the last one ending by closing (design: Slice 2 rules).</summary>
internal static class SlotStarts
{
    public static IReadOnlyList<TimeOnly> For(TimeOnly opens, TimeOnly closes, int slotMinutes)
    {
        var starts = new List<TimeOnly>();
        var end = (int)closes.ToTimeSpan().TotalMinutes;
        for (var start = (int)opens.ToTimeSpan().TotalMinutes; start + slotMinutes <= end; start += slotMinutes)
        {
            starts.Add(TimeOnly.FromTimeSpan(TimeSpan.FromMinutes(start)));
        }

        return starts;
    }
}
