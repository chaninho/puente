using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;
using Puente.Api.BackgroundServices;
using Puente.Api.Data.Entities;
using Puente.Api.Services;

namespace Puente.Api.Tests;

public sealed class PuenteApiFactory : WebApplicationFactory<Program>
{
    public const string JwtKey = "integration-tests-signing-key-with-at-least-32-characters";
    public const string JwtIssuer = "Puente.Tests";
    public const string JwtAudience = "Puente.Tests.Client";

    protected override IHost CreateHost(IHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureHostConfiguration(configuration =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Default"] =
                    "Host=localhost;Port=5432;Database=puente_tests;Username=postgres;Password=postgres",
                ["Jwt:Key"] = JwtKey,
                ["Jwt:Issuer"] = JwtIssuer,
                ["Jwt:Audience"] = JwtAudience,
                ["Jwt:AccessTokenMinutes"] = "15",
                ["Jwt:RefreshTokenDays"] = "7",
                ["Email:Provider"] = "Log",
                ["Email:VerificationRequired"] = "false",
                ["Seed:Enabled"] = "false",
            });
        });

        return base.CreateHost(builder);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            // Evita que el worker de plazos consulte la base de datos durante las pruebas.
            var worker = services.SingleOrDefault(descriptor =>
                descriptor.ServiceType == typeof(IHostedService)
                && descriptor.ImplementationType == typeof(DeadlineWorker));
            if (worker is not null) services.Remove(worker);
        });
    }

    public HttpClient CreateClientWithRole(string role)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", CreateToken(role));
        return client;
    }

    public string CreateToken(string role)
    {
        using var scope = Services.CreateScope();
        var tokens = scope.ServiceProvider.GetRequiredService<ITokenService>();
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            FirstName = "Prueba",
            LastName = role,
            Email = $"{role.ToLowerInvariant()}@puente.test",
        };
        return tokens.CreateAccessToken(user, role).Token;
    }

    public string CreateInvalidToken(string tokenKind)
    {
        var key = tokenKind == "wrong-key"
            ? "another-signing-key-with-at-least-32-characters-long"
            : JwtKey;
        var issuer = tokenKind == "wrong-issuer" ? "OtroEmisor" : JwtIssuer;
        var audience = tokenKind == "wrong-audience" ? "OtroCliente" : JwtAudience;
        var expires = tokenKind == "expired"
            ? DateTime.UtcNow.AddMinutes(-5)
            : DateTime.UtcNow.AddMinutes(15);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, Guid.NewGuid().ToString()),
            new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()),
            new Claim(ClaimTypes.Role, "Estudiante"),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
        };

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            notBefore: expires.AddMinutes(-15),
            expires: expires,
            signingCredentials: new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
                SecurityAlgorithms.HmacSha256));

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
