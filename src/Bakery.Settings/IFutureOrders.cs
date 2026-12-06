namespace Bakery.Settings;

/// <summary>
/// Reserved orders with a pickup date after today, which lock the time zone (AC-028). Ordering implements it
/// (<c>FutureOrders</c>); Settings can't reference Ordering, which depends on Settings (design, Slice 3 rules).
/// </summary>
public interface IFutureOrders
{
    Task<int> CountReservedAfterAsync(DateOnly today, CancellationToken ct);
}
