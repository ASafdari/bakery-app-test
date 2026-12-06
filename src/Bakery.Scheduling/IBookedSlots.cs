namespace Bakery.Scheduling;

/// <summary>
/// How many orders each slot of a date already holds. Ordering implements it (<c>SlotCounters</c>); Scheduling can't
/// reference Ordering, which already depends on Scheduling (design, Slice 3 rules).
/// </summary>
public interface IBookedSlots
{
    Task<IReadOnlyDictionary<TimeOnly, int>> BookedAsync(DateOnly date, CancellationToken ct);
}
