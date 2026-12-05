namespace Bakery.Catalog;

public sealed record ProductDto(Guid Id, string Name, string? Description, int PriceCents, int MaxPerOrder, bool OnSale);

/// <summary>What the owner submits. <see cref="Price"/> is text such as "4,80" or "4.80" (AC-027).</summary>
public sealed record ProductInput(string Name, string? Description, string Price, int MaxPerOrder, bool OnSale);

/// <summary>What Ordering needs to price and check an order line.</summary>
public sealed record ProductForOrder(Guid Id, string Name, int PriceCents, int MaxPerOrder, bool OnSale);
