namespace Bakery.Catalog;

/// <summary>A bread the owner offers. Orders keep their own copy of name and price (AC-020).</summary>
internal sealed class Product
{
    public Guid Id { get; init; }
    public required string Name { get; set; }
    public string? Description { get; set; }
    public int PriceCents { get; set; }
    public int MaxPerOrder { get; set; }
    public bool OnSale { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
