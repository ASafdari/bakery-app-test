using Bakery.SharedKernel;
using Microsoft.EntityFrameworkCore;

namespace Bakery.Catalog;

/// <summary>The Catalog module's public API: the owner's bread list (AC-020) and what Ordering needs.</summary>
public sealed class CatalogService(CatalogDbContext db, TimeProvider time)
{
    public const int NameMaxLength = 120;
    public const int DescriptionMaxLength = 200;
    public const int MaxPerOrderLimit = 999;

    /// <summary>On-sale bread first, then in the order it was added (ids are UUIDv7, so they sort by creation time).</summary>
    public async Task<IReadOnlyList<ProductDto>> ListAsync(bool onSaleOnly, CancellationToken ct) =>
        await db.Products.AsNoTracking()
            .Where(p => !onSaleOnly || p.OnSale)
            .OrderByDescending(p => p.OnSale).ThenBy(p => p.Id)
            .Select(p => new ProductDto(p.Id, p.Name, p.Description, p.PriceCents, p.MaxPerOrder, p.OnSale))
            .ToListAsync(ct);

    public async Task<Result<ProductDto>> GetAsync(Guid id, CancellationToken ct)
    {
        var dto = await db.Products.AsNoTracking().Where(p => p.Id == id)
            .Select(p => new ProductDto(p.Id, p.Name, p.Description, p.PriceCents, p.MaxPerOrder, p.OnSale))
            .FirstOrDefaultAsync(ct);
        return dto is null ? NotFound() : Result<ProductDto>.Ok(dto);
    }

    public async Task<Result<ProductDto>> CreateAsync(ProductInput input, CancellationToken ct)
    {
        var validation = Validate(input);
        if (validation.Value is not { } valid)
        {
            return Result<ProductDto>.Fail(validation.Error!); // no Value means Validate returned Fail
        }

        var now = time.GetUtcNow();
        var product = new Product
        {
            Id = Guid.CreateVersion7(now),
            Name = valid.Name,
            Description = valid.Description,
            PriceCents = valid.PriceCents,
            MaxPerOrder = valid.MaxPerOrder,
            OnSale = valid.OnSale,
            UpdatedAt = now,
        };
        db.Products.Add(product);
        await db.SaveChangesAsync(ct);
        return Result<ProductDto>.Ok(ToDto(product));
    }

    public async Task<Result<ProductDto>> UpdateAsync(Guid id, ProductInput input, CancellationToken ct)
    {
        var validation = Validate(input);
        if (validation.Value is not { } valid)
        {
            return Result<ProductDto>.Fail(validation.Error!); // no Value means Validate returned Fail
        }

        var product = await db.Products.FirstOrDefaultAsync(p => p.Id == id, ct);
        if (product is null)
        {
            return NotFound();
        }

        product.Name = valid.Name;
        product.Description = valid.Description;
        product.PriceCents = valid.PriceCents;
        product.MaxPerOrder = valid.MaxPerOrder;
        product.OnSale = valid.OnSale;
        product.UpdatedAt = time.GetUtcNow();
        await db.SaveChangesAsync(ct);
        return Result<ProductDto>.Ok(ToDto(product));
    }

    /// <summary>Current name, price and limits for the given products; unknown ids are left out.</summary>
    public async Task<IReadOnlyDictionary<Guid, ProductForOrder>> GetForOrderAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct) =>
        await db.Products.AsNoTracking()
            .Where(p => ids.Contains(p.Id))
            .Select(p => new ProductForOrder(p.Id, p.Name, p.PriceCents, p.MaxPerOrder, p.OnSale))
            .ToDictionaryAsync(p => p.Id, ct);

    private sealed record ValidProduct(string Name, string? Description, int PriceCents, int MaxPerOrder, bool OnSale);

    private static Result<ValidProduct> Validate(ProductInput input)
    {
        var fields = new Dictionary<string, string[]>();
        var name = input.Name?.Trim() ?? "";
        var description = string.IsNullOrWhiteSpace(input.Description) ? null : input.Description.Trim();

        if (name.Length == 0)
        {
            fields["name"] = ["Enter a name for this bread."];
        }
        else if (name.Length > NameMaxLength)
        {
            fields["name"] = [$"Use {NameMaxLength} characters or fewer."];
        }

        if (description is { Length: > DescriptionMaxLength })
        {
            fields["description"] = [$"Use {DescriptionMaxLength} characters or fewer."];
        }

        var price = PriceParser.ParseCents(input.Price);
        if (price.Error?.Fields is { } priceFields)
        {
            fields["price"] = priceFields["price"];
        }

        if (input.MaxPerOrder is < 1 or > MaxPerOrderLimit)
        {
            fields["maxPerOrder"] = [$"Enter a number from 1 to {MaxPerOrderLimit}."];
        }

        return fields.Count > 0
            ? Result<ValidProduct>.Fail(new Error("catalog.validation", "Check the highlighted fields.", ErrorKind.Validation, fields))
            : Result<ValidProduct>.Ok(new ValidProduct(name, description, price.Value, input.MaxPerOrder, input.OnSale));
    }

    private static ProductDto ToDto(Product p) => new(p.Id, p.Name, p.Description, p.PriceCents, p.MaxPerOrder, p.OnSale);

    private static Result<ProductDto> NotFound() =>
        Result<ProductDto>.Fail(new Error("catalog.not_found", "That bread doesn't exist.", ErrorKind.NotFound));
}
