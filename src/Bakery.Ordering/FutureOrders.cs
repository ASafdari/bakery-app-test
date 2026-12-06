using Bakery.Settings;
using Microsoft.EntityFrameworkCore;

namespace Bakery.Ordering;

/// <summary>Reserved orders after today, which lock the bakery's time zone (AC-028); Settings reads it through <see cref="IFutureOrders"/>.</summary>
public sealed class FutureOrders(OrderingDbContext db) : IFutureOrders
{
    public Task<int> CountReservedAfterAsync(DateOnly today, CancellationToken ct) =>
        db.Orders.AsNoTracking().CountAsync(o => o.PickupDate > today && o.Status == OrderStatus.Reserved, ct);
}
