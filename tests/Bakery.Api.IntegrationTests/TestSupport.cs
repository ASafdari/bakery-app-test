using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Bakery.Catalog;
using Bakery.Ordering;
using Bakery.Scheduling;
using Bakery.SharedKernel;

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

/// <summary>Sets up the bakery the way the owner would, and orders the way the BFF does.</summary>
public static class Shop
{
    // Tuesday 24 November 2026, 10:00 in Amsterdam (the seeded zone): Wednesday 25 is tomorrow, bookable until 18:00 today.
    public static readonly DateTimeOffset Morning = new(2026, 11, 24, 9, 0, 0, TimeSpan.Zero);

    public static ScheduleInput Week(int capacity = 15, TimeOnly? cutoff = null) => new(
        [.. Enum.GetValues<DayOfWeek>().Select(d => new DayHours(d, new TimeOnly(8, 0), new TimeOnly(10, 0)))],
        30, capacity, cutoff ?? new TimeOnly(18, 0));

    public static async Task SetWeek(ApiHost api, ScheduleInput week, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(api);
        var response = await api.ClientWith(Permissions.AdminSchedule)
            .PutAsJsonAsync(new Uri("/api/admin/schedule", UriKind.Relative), week, Json.Options, ct);
        response.EnsureSuccessStatusCode();
    }

    public static async Task<Guid> AddBread(ApiHost api, CancellationToken ct, string name = "Seeded rye", string price = "4,80", int max = 6)
    {
        ArgumentNullException.ThrowIfNull(api);
        var response = await api.ClientWith(Permissions.AdminCatalog)
            .PostAsJsonAsync(new Uri("/api/admin/products", UriKind.Relative), new ProductInput(name, null, price, max, true), Json.Options, ct);
        response.EnsureSuccessStatusCode();
        var product = await response.Content.ReadFromJsonAsync<ProductDto>(Json.Options, ct);
        return product!.Id;
    }

    /// <summary>An anonymous client as the BFF calls for one customer: their address in X-Forwarded-For (design, Slice 3 rules).</summary>
    public static HttpClient Customer(ApiHost api, string address = "203.0.113.10")
    {
        ArgumentNullException.ThrowIfNull(api);
        var client = api.CreateClient();
        client.DefaultRequestHeaders.Add("X-Forwarded-For", address);
        return client;
    }

    public static PlaceOrderRequest Order(Guid bread, string date = "2026-11-25", string time = "08:30", int quantity = 1,
        string name = "Ana Ruiz", string email = "ana.ruiz@example.com", string? phone = null) =>
        new([new LineRequest(bread, quantity)], Day(date), TimeOnly.ParseExact(time, "HH:mm", CultureInfo.InvariantCulture),
            name, email, phone);

    public static DateOnly Day(string iso) => DateOnly.ParseExact(iso, "yyyy-MM-dd", CultureInfo.InvariantCulture);
}
