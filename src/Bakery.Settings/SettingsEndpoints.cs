using Bakery.SharedKernel;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;

namespace Bakery.Settings;

/// <summary>HTTP endpoints of the Settings module: public bakery details and the owner's settings (AC-026).</summary>
public static class SettingsEndpoints
{
    public static IEndpointRouteBuilder MapSettings(this IEndpointRouteBuilder endpoints)
    {
        // Anonymous on purpose: customer pages show the bakery's name, address and privacy notice without signing in.
        endpoints.MapGet("/api/settings/public", GetPublic).AllowAnonymous().WithName("GetPublicSettings");

        var admin = endpoints.MapGroup("/api/admin/settings").RequireAuthorization(Permissions.AdminSettings);
        admin.MapGet("", Get).WithName("AdminGetSettings");
        admin.MapPut("", Save).WithName("AdminSaveSettings").Produces<SettingsDto>().ProducesValidationProblem();
        return endpoints;
    }

    private static async Task<Ok<PublicSettingsDto>> GetPublic(SettingsService settings, CancellationToken ct) =>
        TypedResults.Ok(await settings.GetPublicAsync(ct));

    private static async Task<Ok<SettingsDto>> Get(SettingsService settings, CancellationToken ct) =>
        TypedResults.Ok(await settings.GetAsync(ct));

    private static async Task<IResult> Save(SettingsInput input, SettingsService settings, CancellationToken ct) =>
        (await settings.SaveAsync(input, ct)).ToHttp(TypedResults.Ok);
}
