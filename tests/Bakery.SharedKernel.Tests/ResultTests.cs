using Bakery.SharedKernel;

namespace Bakery.SharedKernel.Tests;

public class ResultTests
{
    [Fact]
    public void Ok_holds_the_value()
    {
        var result = Result<string>.Ok("bread");

        Assert.True(result.IsSuccess);
        Assert.Equal("bread", result.Value);
        Assert.Null(result.Error);
    }

    [Fact]
    public void Fail_holds_the_error()
    {
        var error = new Error("catalog.not_found", "No such bread.", ErrorKind.NotFound);

        var result = Result<string>.Fail(error);

        Assert.False(result.IsSuccess);
        Assert.Equal(error, result.Error);
    }
}
