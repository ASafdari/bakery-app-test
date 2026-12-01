using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Bakery.Settings;

/// <summary>Registers the Settings module (schema `settings`). Its services and endpoints arrive with its slice.</summary>
public static class SettingsModule
{
    public static IServiceCollection AddSettings(this IServiceCollection services, IConfiguration configuration) => services;

    public static IEndpointRouteBuilder MapSettings(this IEndpointRouteBuilder endpoints) => endpoints;
}
