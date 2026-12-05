using Bakery.Catalog;
using Bakery.SharedKernel;

namespace Bakery.Catalog.Tests;

public class PriceParserTests
{
    [Theory]
    [InlineData("4,80", 480)]
    [InlineData("4.80", 480)]
    [InlineData("4,8", 480)]
    [InlineData("4", 400)]
    [InlineData(" 12.05 ", 1205)]
    [InlineData("1234.50", 123450)]
    [InlineData("0.01", 1)]
    public void Accepts_a_comma_or_a_dot_as_the_decimal_separator(string input, int cents)
    {
        var result = PriceParser.ParseCents(input);

        Assert.True(result.IsSuccess);
        Assert.Equal(cents, result.Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("4,8O")]
    [InlineData("4.805")]
    [InlineData("4,80,1")]
    [InlineData("1.234,50")]
    [InlineData("-4.80")]
    [InlineData("€4.80")]
    [InlineData("0")]
    [InlineData("0,00")]
    [InlineData("100000.00")]
    [InlineData("10000")]
    [InlineData("99999,99")]
    [InlineData("\u0664,\u0668\u0660")] // Arabic-Indic digits: .NET's \d matches them, int.Parse doesn't
    [InlineData("\uFF14.80")] // a full-width 4
    public void Rejects_anything_but_digits_and_one_separator_with_up_to_two_decimals(string input)
    {
        var result = PriceParser.ParseCents(input);

        Assert.False(result.IsSuccess);
        Assert.Equal("catalog.validation", result.Error!.Code);
        Assert.Equal(ErrorKind.Validation, result.Error.Kind);
        Assert.Contains("price", result.Error.Fields!.Keys);
    }
}
