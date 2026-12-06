using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bakery.Api.IntegrationTests;

/// <summary>A clock that stays at one instant, so slot and cutoff tests don't depend on when they run.</summary>
public sealed class FixedTime(DateTimeOffset utcNow) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => utcNow;
}

/// <summary>The API's JSON settings as a client sees them (web defaults, enums as snake_case strings).</summary>
public static class Json
{
    public static JsonSerializerOptions Options { get; } = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower) },
    };
}
