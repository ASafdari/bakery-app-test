using Bakery.Catalog;
using Bakery.SharedKernel;

namespace Bakery.Ordering;

/// <summary>Checks a customer's order (AC-006) and prices it from the catalog (AC-003). Phone rule: design, Slice 3.</summary>
internal static class OrderRules
{
    public const int NameMaxLength = 80;
    public const int PhoneMaxLength = 30;
    public const int PhoneMinDigits = 6;

    public sealed record ValidOrder(IReadOnlyList<LineRequest> Lines, DateOnly Date, TimeOnly SlotStart, string Name, string Email, string? Phone);

    public static Result<ValidOrder> Validate(PlaceOrderRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var fields = new Dictionary<string, string[]>();
        var name = request.Name?.Trim() ?? "";
        var email = request.Email?.Trim() ?? "";
        var phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim();
        var lines = request.Lines ?? [];

        if (name.Length is 0 or > NameMaxLength)
        {
            fields["name"] = [name.Length == 0 ? "Enter your name so we can find your order" : $"Use {NameMaxLength} characters or fewer."];
        }

        if (!EmailAddresses.IsValid(email))
        {
            fields["email"] = ["Enter a full email address, like ana@example.com"];
        }

        if (phone is not null && !IsPhone(phone))
        {
            fields["phone"] = [$"Enter a phone number with at least {PhoneMinDigits} digits, or leave it empty."];
        }

        // A JSON null element binds as null despite the non-nullable type.
        if (lines.Any(l => l is null))
        {
            fields["lines"] = ["Choose at least one bread."];
            return Result<ValidOrder>.Fail(new Error("ordering.validation", "Check the highlighted fields.", ErrorKind.Validation, fields));
        }

        if (lines.Count == 0 || lines.Select(l => l.ProductId).Distinct().Count() != lines.Count)
        {
            fields["lines"] = ["Choose at least one bread."];
        }

        foreach (var line in lines.Where(l => l.Quantity < 1))
        {
            fields[LineField(line.ProductId)] = ["Choose at least 1."];
        }

        return fields.Count > 0
            ? Result<ValidOrder>.Fail(new Error("ordering.validation", "Check the highlighted fields.", ErrorKind.Validation, fields))
            : Result<ValidOrder>.Ok(new ValidOrder(lines, request.Date, request.SlotStart, name, email, phone));
    }

    /// <summary>Names and prices each line from the catalog as it is now; the request's own say ends at id and quantity.</summary>
    public static Result<IReadOnlyList<OrderLine>> PriceLines(IReadOnlyList<LineRequest> lines, IReadOnlyDictionary<Guid, ProductForOrder> catalog)
    {
        ArgumentNullException.ThrowIfNull(lines);
        ArgumentNullException.ThrowIfNull(catalog);
        var unavailable = lines.Where(l => !catalog.TryGetValue(l.ProductId, out var p) || !p.OnSale).ToList();
        if (unavailable.Count > 0)
        {
            return Fail("ordering.product_unavailable", "Some bread is no longer available.", ErrorKind.Validation,
                unavailable.ToDictionary(l => LineField(l.ProductId), l => new[] { catalog.TryGetValue(l.ProductId, out var p)
                    ? $"{p.Name} is no longer available." : "This bread is no longer available." }));
        }

        var overMax = lines.Where(l => l.Quantity > catalog[l.ProductId].MaxPerOrder).ToList();
        if (overMax.Count > 0)
        {
            return Fail("ordering.quantity_over_max", "Some quantities are above what one order can take.", ErrorKind.Validation,
                overMax.ToDictionary(l => LineField(l.ProductId), l => new[] { $"You can order up to {catalog[l.ProductId].MaxPerOrder} of {catalog[l.ProductId].Name}." }));
        }

        return Result<IReadOnlyList<OrderLine>>.Ok([.. lines.Select((l, i) =>
            new OrderLine(i + 1, l.ProductId, catalog[l.ProductId].Name, catalog[l.ProductId].PriceCents, l.Quantity))]);
    }

    /// <summary>The field key for one bread's quantity, such as <c>lines.{productId}</c>.</summary>
    public static string LineField(Guid productId) => $"lines.{productId}";

    private static bool IsPhone(string phone) =>
        phone.Length <= PhoneMaxLength
        && phone.All(c => char.IsAsciiDigit(c) || c is ' ' or '+' or '-' or '(' or ')' or '.')
        && phone.Count(char.IsAsciiDigit) >= PhoneMinDigits;

    private static Result<IReadOnlyList<OrderLine>> Fail(string code, string message, ErrorKind kind, Dictionary<string, string[]> fields) =>
        Result<IReadOnlyList<OrderLine>>.Fail(new Error(code, message, kind, fields));
}
