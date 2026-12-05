using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Bakery.Settings;

/// <summary>Registers the Settings module (schema <c>settings</c>): bakery details, formats and time zone.</summary>
public static class SettingsModule
{
    public static IServiceCollection AddSettings(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Bakery")
            ?? throw new InvalidOperationException("ConnectionStrings:Bakery is not set.");
        services.AddDbContext<SettingsDbContext>(o => o.UseNpgsql(connectionString, SettingsDb.Configure));
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<SettingsService>();
        return services;
    }
}
