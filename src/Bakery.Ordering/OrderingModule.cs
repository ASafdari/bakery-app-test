using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Bakery.Ordering;

/// <summary>Registers the Ordering module (schema `ordering`). Its services and endpoints arrive with its slice.</summary>
public static class OrderingModule
{
    public static IServiceCollection AddOrdering(this IServiceCollection services, IConfiguration configuration) => services;

    public static IEndpointRouteBuilder MapOrdering(this IEndpointRouteBuilder endpoints) => endpoints;
}
