using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace Bakery.Api.IntegrationTests;

/// <summary>The real API against the fixture's Postgres, with a local signing key standing in for Keycloak.</summary>
// Any public type from Bakery.Api marks the entry assembly; `Program` is ambiguous here because the migrator has one too.
public sealed class ApiHost(string connectionString, TimeProvider? time = null) : WebApplicationFactory<Bakery.Api.MeResponse>
{
    private const string Issuer = "https://keycloak.test/realms/bakery";
    private const string Audience = "bakery-api";
    private static readonly SymmetricSecurityKey Key = new(Encoding.UTF8.GetBytes("integration-signing-key-long-enough-for-hs256"));

    public HttpClient ClientWith(params string[] permissions)
    {
        var client = CreateClient();
        var claims = new List<Claim> { new("sub", "user-1") };
        claims.AddRange(permissions.Select(p => new Claim("permissions", p)));
        var token = new JwtSecurityToken(Issuer, Audience, claims, expires: DateTime.UtcNow.AddMinutes(5),
            signingCredentials: new SigningCredentials(Key, SecurityAlgorithms.HmacSha256));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", new JwtSecurityTokenHandler().WriteToken(token));
        return client;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Bakery", connectionString);
        builder.UseSetting("Auth:Authority", Issuer);
        builder.UseSetting("Auth:Audience", Audience);
        // Keeps test output to the results; the API's own warnings and errors still show.
        builder.UseSetting("Logging:LogLevel:Default", "Warning");
        builder.ConfigureTestServices(services =>
        {
            services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
            {
                var metadata = new OpenIdConnectConfiguration { Issuer = Issuer };
                metadata.SigningKeys.Add(Key);
                options.Configuration = metadata;
                options.ConfigurationManager = new StaticConfigurationManager<OpenIdConnectConfiguration>(metadata);
            });
            if (time is not null)
            {
                services.AddSingleton(time); // the last registration wins: the bakery clock reads this time
            }
        });
    }
}
