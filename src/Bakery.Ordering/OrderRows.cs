namespace Bakery.Ordering;

/// <summary>One row of <c>ordering.orders</c>. Name and contact are nullable: erasure and retention clear them (AC-030, AC-031).</summary>
internal sealed class OrderRow
{
    public Guid Id { get; init; }
    public string Code { get; init; } = "";
    public DateOnly PickupDate { get; init; }
    public TimeOnly SlotStart { get; init; }
    public OrderStatus Status { get; set; }
    public string? Name { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public int TotalCents { get; init; }
    public byte[] ConfirmationTokenHash { get; init; } = [];
    public DateTimeOffset CreatedAt { get; init; }
    public List<OrderLineRow> Lines { get; init; } = [];
}

/// <summary>One line of an order, with the bread's name and price as they were when ordered (AC-020).</summary>
internal sealed class OrderLineRow
{
    public Guid OrderId { get; init; }
    public int LineNo { get; init; }
    public Guid ProductId { get; init; }
    public string ProductName { get; init; } = "";
    public int UnitPriceCents { get; init; }
    public int Quantity { get; init; }
}

/// <summary>Orders taken per slot; the place-order transaction increments it only below capacity (ADR 0005).</summary>
internal sealed class SlotCounterRow
{
    public DateOnly PickupDate { get; init; }
    public TimeOnly SlotStart { get; init; }
    public int Booked { get; set; }
}

/// <summary>An event written in the same transaction as the order; the dispatcher (slice 4) hands it on (ADR 0006).</summary>
internal sealed class OutboxRow
{
    public Guid Id { get; init; }
    public string Type { get; init; } = "";
    public string Payload { get; init; } = "{}";
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? DispatchedAt { get; set; }
}
