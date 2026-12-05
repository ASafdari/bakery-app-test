using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Bakery.Scheduling;

/// <summary>Registers the Scheduling module (schema <c>scheduling</c>): opening hours, slots and closed dates.</summary>
public static class SchedulingModule
{
    public static IServiceCollection AddScheduling(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Bakery")
            ?? throw new InvalidOperationException("ConnectionStrings:Bakery is not set.");
        services.AddDbContext<SchedulingDbContext>(o => o.UseNpgsql(connectionString, SchedulingDb.Configure));
        services.AddScoped<ScheduleService>();
        return services;
    }
}
