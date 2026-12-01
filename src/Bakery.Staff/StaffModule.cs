using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Bakery.Staff;

/// <summary>Registers the Staff module (schema `staff`). Its services and endpoints arrive with its slice.</summary>
public static class StaffModule
{
    public static IServiceCollection AddStaff(this IServiceCollection services, IConfiguration configuration) => services;

    public static IEndpointRouteBuilder MapStaff(this IEndpointRouteBuilder endpoints) => endpoints;
}
