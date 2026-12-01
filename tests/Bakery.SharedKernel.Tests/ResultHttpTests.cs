using Bakery.SharedKernel;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace Bakery.SharedKernel.Tests;

public class ResultHttpTests
{
    [Fact]
    public void Success_uses_the_ok_mapping()
    {
        var result = Result<int>.Ok(42);

        var http = result.ToHttp(value => TypedResults.Ok(value));

        var ok = Assert.IsType<Ok<int>>(http);
        Assert.Equal(42, ok.Value);
    }

    [Theory]
    [InlineData(ErrorKind.Validation, StatusCodes.Status400BadRequest)]
    [InlineData(ErrorKind.NotFound, StatusCodes.Status404NotFound)]
    [InlineData(ErrorKind.Conflict, StatusCodes.Status409Conflict)]
    [InlineData(ErrorKind.Forbidden, StatusCodes.Status403Forbidden)]
    public void Failure_becomes_problem_details_with_the_kind_status(ErrorKind kind, int status)
    {
        var result = Result<int>.Fail(new Error("orders.something", "Something went wrong.", kind));

        var problem = Assert.IsType<ProblemHttpResult>(result.ToHttp(value => TypedResults.Ok(value)));

        Assert.Equal(status, problem.StatusCode);
        Assert.Equal("Something went wrong.", problem.ProblemDetails.Detail);
        Assert.Equal("orders.something", problem.ProblemDetails.Extensions["code"]);
    }

    [Fact]
    public void Validation_failure_carries_the_field_errors()
    {
        var fields = new Dictionary<string, string[]> { ["email"] = ["Enter a full email address."] };
        var result = Result<int>.Fail(new Error("ordering.validation", "Check the highlighted fields.", ErrorKind.Validation, fields));

        var problem = Assert.IsType<ValidationProblem>(result.ToHttp(value => TypedResults.Ok(value)));

        Assert.Equal(StatusCodes.Status400BadRequest, problem.StatusCode);
        Assert.Equal("ordering.validation", problem.ProblemDetails.Extensions["code"]);
        Assert.Equal(["Enter a full email address."], problem.ProblemDetails.Errors["email"]);
    }
}
