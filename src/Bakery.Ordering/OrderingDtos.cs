namespace Bakery.Ordering;

/// <summary>A customer's order as the BFF sends it: product ids and quantities only; prices come from Catalog.</summary>
public sealed record PlaceOrderRequest(IReadOnlyList<LineRequest> Lines, DateOnly Date, TimeOnly SlotStart,
    string Name, string Email, string? Phone);

public sealed record LineRequest(Guid ProductId, int Quantity);

/// <summary>What the confirmation link needs: the order id and its one-time-shown token.</summary>
public sealed record PlacedOrderDto(Guid OrderId, string Code, string ConfirmationToken);

public enum OrderStatus { Reserved, Collected, NoShow, Cancelled }

/// <summary>The confirmation page (AC-003): code, slot, items with the prices paid, total, and when cancelling stops.</summary>
public sealed record ConfirmationDto(string Code, OrderStatus Status, DateOnly Date, TimeOnly SlotStart, string Email,
    IReadOnlyList<ConfirmationLineDto> Lines, int TotalCents, DateOnly CancelUntilDate, TimeOnly CancelUntilTime);

public sealed record ConfirmationLineDto(string Name, int UnitPriceCents, int Quantity);

/// <summary>One priced line of an order: the bread's name and price when it was ordered (AC-020).</summary>
public sealed record OrderLine(int LineNo, Guid ProductId, string ProductName, int UnitPriceCents, int Quantity);
