using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Bakery.Scheduling;

/// <summary>Registers the Scheduling module (schema `scheduling`). Its services and endpoints arrive with its slice.</summary>
public static class SchedulingModule
{
    public static IServiceCollection AddScheduling(this IServiceCollection services, IConfiguration configuration) => services;

    public static IEndpointRouteBuilder MapScheduling(this IEndpointRouteBuilder endpoints) => endpoints;
}
