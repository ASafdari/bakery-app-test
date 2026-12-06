using System.Net;
using System.Security.Claims;
using System.Threading.RateLimiting;
using System.Text.Json;
using System.Text.Json.Serialization;
using Bakery.Api;
using Bakery.Api.Health;
using Bakery.Catalog;
using Bakery.Notifications;
using Bakery.Ordering;
using Bakery.Scheduling;
using Bakery.Settings;
using Bakery.SharedKernel;
using Bakery.Staff;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole(o => o.IncludeScopes = true);
builder.Logging.Configure(o => o.ActivityTrackingOptions = ActivityTrackingOptions.TraceId | ActivityTrackingOptions.SpanId);

var connectionString = builder.Configuration.GetConnectionString("Bakery")
    ?? throw new InvalidOperationException("ConnectionStrings:Bakery is not set.");
builder.Services.AddSingleton(_ => NpgsqlDataSource.Create(connectionString));

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Authority = builder.Configuration["Auth:Authority"];
        options.Audience = builder.Configuration["Auth:Audience"];
        // In Docker the API fetches Keycloak's metadata on the internal network; tokens still carry the public issuer.
        if (builder.Configuration["Auth:MetadataAddress"] is { Length: > 0 } metadata)
        {
            options.MetadataAddress = metadata;
            options.RequireHttpsMetadata = metadata.StartsWith("https://", StringComparison.Ordinal);
            options.TokenValidationParameters.ValidIssuer = builder.Configuration["Auth:Authority"];
        }
        options.MapInboundClaims = false;
        options.TokenValidationParameters.NameClaimType = "sub";
    });

var authorization = builder.Services.AddAuthorizationBuilder()
    // Deny by default: every endpoint needs a signed-in caller unless it opts out explicitly.
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
foreach (var permission in Permissions.All)
{
    authorization.AddPolicy(permission, p => p.RequireClaim(Permissions.ClaimType, permission));
}

// Numbers must be JSON numbers, not strings: stricter input, and the OpenAPI document says "integer".
// Enums travel as snake_case strings, as the API contract writes them (slot state `too_late`, day `monday`).
builder.Services.ConfigureHttpJsonOptions(o =>
{
    o.SerializerOptions.NumberHandling = JsonNumberHandling.Strict;
    o.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower, allowIntegerValues: false));
});
// Unbound bodies get ASP.NET's 400 in every environment (design, API contract). Development
// would otherwise throw, and the exception handler would turn that into a 500.
builder.Services.Configure<RouteHandlerOptions>(o => o.ThrowOnBadRequest = false);
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi(o => o.AddDocumentTransformer((document, _, _) =>
{
    document.Info.Title = "Bakery API";
    document.Info.Version = "v1";
    return Task.CompletedTask;
}));
// Design Q2: 10 anonymous writes per 10 minutes per customer address. /api is reachable only from the BFF (Caddy
// doesn't route it), so the BFF's X-Forwarded-For carries the customer's address (design, Slice 3 rules).
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy(RateLimits.PublicWrites, context => RateLimitPartition.GetFixedWindowLimiter(
        CustomerAddress(context),
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(10), QueueLimit = 0 }));
});

builder.Services.AddHealthChecks().AddCheck<PostgresHealthCheck>("postgres", tags: ["ready"]);

builder.Services
    .AddCatalog(builder.Configuration)
    .AddScheduling(builder.Configuration)
    .AddSettings(builder.Configuration)
    .AddOrdering(builder.Configuration)
    .AddNotifications(builder.Configuration)
    .AddStaff(builder.Configuration);
// Seams the lower modules declare and Ordering implements (design, Slice 3 rules).
builder.Services.AddScoped<IBookedSlots>(sp => sp.GetRequiredService<SlotCounters>());
builder.Services.AddScoped<IFutureOrders>(sp => sp.GetRequiredService<FutureOrders>());

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

if (app.Environment.IsDevelopment())
{
    // Development only: the committed copy (src/Bakery.Api/openapi.json) feeds the web app's typed client.
    app.MapOpenApi().AllowAnonymous();
}

// Anonymous on purpose: container and proxy probes have no token.
app.MapHealthChecks("/health/live", new() { Predicate = _ => false }).AllowAnonymous();
app.MapHealthChecks("/health/ready", new() { Predicate = c => c.Tags.Contains("ready") }).AllowAnonymous();

app.MapGet("/api/me", (ClaimsPrincipal user) => TypedResults.Ok(new MeResponse(
        user.FindFirstValue("sub") ?? "",
        [.. user.FindAll(Permissions.ClaimType).Select(c => c.Value)])))
    .WithName("GetMe");

app.MapCatalog().MapScheduling().MapSettings().MapOrdering().MapNotifications().MapStaff();

await app.RunAsync();

// The first X-Forwarded-For entry is what the BFF set; without one (tests, probes) the connection's own address.
static string CustomerAddress(HttpContext context) =>
    context.Request.Headers["X-Forwarded-For"].ToString().Split(',')[0].Trim() is { Length: > 0 } forwarded
    && IPAddress.TryParse(forwarded, out var address)
        ? address.ToString()
        : context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

public partial class Program;
