using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Bakery.Catalog;

/// <summary>Registers the Catalog module (schema <c>catalog</c>): bread the owner offers.</summary>
public static class CatalogModule
{
    public static IServiceCollection AddCatalog(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Bakery")
            ?? throw new InvalidOperationException("ConnectionStrings:Bakery is not set.");
        services.AddDbContext<CatalogDbContext>(o => o.UseNpgsql(connectionString, CatalogDb.Configure));
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<CatalogService>();
        return services;
    }
}
