using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Bakery.Catalog;

/// <summary>Registers the Catalog module (schema `catalog`). Its services and endpoints arrive with its slice.</summary>
public static class CatalogModule
{
    public static IServiceCollection AddCatalog(this IServiceCollection services, IConfiguration configuration) => services;

    public static IEndpointRouteBuilder MapCatalog(this IEndpointRouteBuilder endpoints) => endpoints;
}
