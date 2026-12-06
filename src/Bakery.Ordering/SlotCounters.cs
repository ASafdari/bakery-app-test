using Bakery.Scheduling;
using Microsoft.EntityFrameworkCore;

namespace Bakery.Ordering;

/// <summary>Orders taken per slot of a date (AC-002, AC-022); Scheduling reads it through <see cref="IBookedSlots"/>.</summary>
public sealed class SlotCounters(OrderingDbContext db) : IBookedSlots
{
    public async Task<IReadOnlyDictionary<TimeOnly, int>> BookedAsync(DateOnly date, CancellationToken ct) =>
        await db.SlotCounters.AsNoTracking()
            .Where(c => c.PickupDate == date)
            .ToDictionaryAsync(c => c.SlotStart, c => c.Booked, ct);
}
