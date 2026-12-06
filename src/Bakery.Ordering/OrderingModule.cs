using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Bakery.Ordering;

/// <summary>Registers the Ordering module (schema <c>ordering</c>): orders, slot counters and the outbox.</summary>
public static class OrderingModule
{
    public static IServiceCollection AddOrdering(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Bakery")
            ?? throw new InvalidOperationException("ConnectionStrings:Bakery is not set.");
        services.AddDbContext<OrderingDbContext>(o => o.UseNpgsql(connectionString, OrderingDb.Configure));
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<PlaceOrderHandler>();
        services.AddScoped<OrderConfirmations>();
        services.AddScoped<SlotCounters>();
        services.AddScoped<FutureOrders>();
        return services;
    }

    public static IEndpointRouteBuilder MapOrdering(this IEndpointRouteBuilder endpoints) => endpoints.MapOrderEndpoints();
}
