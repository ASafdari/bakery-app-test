using Microsoft.AspNetCore.Http;

namespace Bakery.SharedKernel;

/// <summary>Maps a <see cref="Result{T}"/> to an HTTP result; failures become RFC 9457 problem details.</summary>
public static class ResultHttp
{
    public static IResult ToHttp<T>(this Result<T> result, Func<T, IResult> ok)
    {
        ArgumentNullException.ThrowIfNull(ok);
        if (result.IsSuccess)
        {
            return ok(result.Value!); // IsSuccess guarantees Value was set by Ok().
        }

        var error = result.Error!; // !IsSuccess means Error is set.
        var extensions = new Dictionary<string, object?> { ["code"] = error.Code };
        var status = error.Kind switch
        {
            ErrorKind.Validation => StatusCodes.Status400BadRequest,
            ErrorKind.NotFound => StatusCodes.Status404NotFound,
            ErrorKind.Conflict => StatusCodes.Status409Conflict,
            ErrorKind.Forbidden => StatusCodes.Status403Forbidden,
            _ => StatusCodes.Status400BadRequest,
        };

        return error.Fields is { Count: > 0 } fields
            ? TypedResults.ValidationProblem(fields, detail: error.Message, extensions: extensions)
            : TypedResults.Problem(detail: error.Message, statusCode: status, extensions: extensions);
    }
}
