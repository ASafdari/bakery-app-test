using Bakery.Catalog;
using Bakery.Ordering;
using Bakery.SharedKernel;

namespace Bakery.Ordering.Tests;

public class OrderRulesTests
{
    private static readonly Guid Rye = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid Baguette = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly DateOnly Saturday = new(2026, 11, 28);

    private static PlaceOrderRequest Order(string name = "Ana Ruiz", string email = "ana@example.com", string? phone = null,
        params LineRequest[] lines) =>
        new(lines.Length > 0 ? lines : [new LineRequest(Rye, 1)], Saturday, new TimeOnly(9, 30), name, email, phone);

    private static readonly Dictionary<Guid, ProductForOrder> Catalog = new()
    {
        [Rye] = new ProductForOrder(Rye, "Seeded rye", 480, 3, true),
        [Baguette] = new ProductForOrder(Baguette, "Baguette", 190, 6, false),
    };

    [Fact]
    public void Accepts_an_order_and_trims_the_details()
    {
        var result = OrderRules.Validate(Order(name: "  Ana Ruiz ", email: " ana@example.com ", phone: " 06 1234 5678 "));

        Assert.True(result.IsSuccess);
        Assert.Equal(("Ana Ruiz", "ana@example.com", "06 1234 5678"), (result.Value!.Name, result.Value.Email, result.Value.Phone));
    }

    [Fact]
    public void Treats_a_blank_phone_as_none()
    {
        Assert.Null(OrderRules.Validate(Order(phone: "  ")).Value!.Phone);
    }

    [Theory]
    [InlineData("", "ana@example.com", null, "name")]
    [InlineData("   ", "ana@example.com", null, "name")]
    [InlineData("Ana", "", null, "email")]
    [InlineData("Ana", "ana@", null, "email")]
    [InlineData("Ana", "ana@example", null, "email")]
    [InlineData("Ana", "ana example.com", null, "email")]
    [InlineData("Ana", "ana@example.com", "call me", "phone")]
    [InlineData("Ana", "ana@example.com", "12345", "phone")] // fewer than 6 digits
    [InlineData("Ana", "ana@example.com", "+31 (0)20 555 0134 ext 99999", "phone")]
    public void Rejects_each_bad_detail_next_to_its_field(string name, string email, string? phone, string field)
    {
        AssertInvalid(OrderRules.Validate(Order(name, email, phone)), "ordering.validation", field);
    }

    [Theory]
    [InlineData("06 1234 5678")]
    [InlineData("+31 (0)20 555 0134")]
    [InlineData("020-555.0134")]
    public void Accepts_common_phone_formats(string phone)
    {
        Assert.True(OrderRules.Validate(Order(phone: phone)).IsSuccess);
    }

    [Fact]
    public void Rejects_names_and_emails_over_their_limits()
    {
        var result = OrderRules.Validate(Order(name: new string('a', 81), email: new string('a', 243) + "@example.com"));

        AssertInvalid(result, "ordering.validation", "name", "email");
    }

    [Fact]
    public void Rejects_an_order_without_bread_or_with_a_zero_quantity()
    {
        AssertInvalid(OrderRules.Validate(Order() with { Lines = [] }), "ordering.validation", "lines");
        AssertInvalid(OrderRules.Validate(Order(lines: new LineRequest(Rye, 0))), "ordering.validation", $"lines.{Rye}");
    }

    [Fact]
    public void Rejects_an_empty_line_instead_of_failing()
    {
        // JSON `"lines": [null]` binds to a null element; it must be a field error, not a 500.
        AssertInvalid(OrderRules.Validate(Order() with { Lines = [null!] }), "ordering.validation", "lines");
    }

    [Fact]
    public void Rejects_the_same_bread_twice()
    {
        AssertInvalid(OrderRules.Validate(Order(lines: [new LineRequest(Rye, 1), new LineRequest(Rye, 2)])), "ordering.validation", "lines");
    }

    [Fact]
    public void Prices_lines_from_the_catalog_not_the_request()
    {
        var result = OrderRules.PriceLines([new LineRequest(Rye, 2)], Catalog);

        Assert.Equal([new OrderLine(1, Rye, "Seeded rye", 480, 2)], result.Value!);
    }

    [Fact]
    public void Rejects_a_quantity_above_the_bread_maximum()
    {
        AssertInvalid(OrderRules.PriceLines([new LineRequest(Rye, 4)], Catalog), "ordering.quantity_over_max", $"lines.{Rye}");
    }

    [Fact]
    public void Rejects_bread_that_is_not_on_sale_or_unknown()
    {
        var unknown = Guid.Parse("33333333-3333-3333-3333-333333333333");

        var result = OrderRules.PriceLines([new LineRequest(Baguette, 1), new LineRequest(unknown, 1)], Catalog);

        AssertInvalid(result, "ordering.product_unavailable", $"lines.{Baguette}", $"lines.{unknown}");
    }

    private static void AssertInvalid<T>(Result<T> result, string code, params string[] fields)
    {
        Assert.False(result.IsSuccess);
        Assert.Equal(code, result.Error!.Code);
        Assert.All(fields, f => Assert.Contains(f, result.Error.Fields!.Keys));
    }
}
