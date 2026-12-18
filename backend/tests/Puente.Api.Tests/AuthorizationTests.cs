using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Puente.Api.Common;

namespace Puente.Api.Tests;

public sealed class AuthorizationTests(PuenteApiFactory factory) : IClassFixture<PuenteApiFactory>
{
    [Theory]
    [InlineData(RoleNames.Estudiante, "GET", "/api/v1/employers/me")]
    [InlineData(RoleNames.Estudiante, "GET", "/api/v1/offers/mine")]
    [InlineData(RoleNames.Estudiante, "POST", "/api/v1/offers")]
    [InlineData(RoleNames.Estudiante, "GET", "/api/v1/admin/stats")]
    [InlineData(RoleNames.Empleador, "GET", "/api/v1/students/me")]
    [InlineData(RoleNames.Empleador, "PUT", "/api/v1/students/me")]
    [InlineData(RoleNames.Empleador, "GET", "/api/v1/students/me/proposals")]
    [InlineData(RoleNames.Empleador, "GET", "/api/v1/admin/stats")]
    [InlineData(RoleNames.Administrador, "GET", "/api/v1/students/me")]
    [InlineData(RoleNames.Administrador, "GET", "/api/v1/employers/me")]
    [InlineData(RoleNames.Administrador, "GET", "/api/v1/offers/mine")]
    [InlineData(RoleNames.Administrador, "POST", "/api/v1/students/00000000-0000-0000-0000-000000000001/interest")]
    public async Task Endpoint_WithWrongRole_ReturnsForbidden(string role, string method, string path)
    {
        using var client = factory.CreateClientWithRole(role);
        using var request = new HttpRequestMessage(new HttpMethod(method), path);

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData(PolicyNames.Estudiante, RoleNames.Estudiante, true)]
    [InlineData(PolicyNames.Estudiante, RoleNames.Empleador, false)]
    [InlineData(PolicyNames.Estudiante, RoleNames.Administrador, false)]
    [InlineData(PolicyNames.Estudiante, null, false)]
    [InlineData(PolicyNames.Empleador, RoleNames.Empleador, true)]
    [InlineData(PolicyNames.Empleador, RoleNames.Estudiante, false)]
    [InlineData(PolicyNames.Empleador, RoleNames.Administrador, false)]
    [InlineData(PolicyNames.Administrador, RoleNames.Administrador, true)]
    [InlineData(PolicyNames.Administrador, RoleNames.Estudiante, false)]
    [InlineData(PolicyNames.Administrador, RoleNames.Empleador, false)]
    [InlineData(PolicyNames.EstudianteOAdmin, RoleNames.Estudiante, true)]
    [InlineData(PolicyNames.EstudianteOAdmin, RoleNames.Administrador, true)]
    [InlineData(PolicyNames.EstudianteOAdmin, RoleNames.Empleador, false)]
    [InlineData(PolicyNames.EmpleadorOAdmin, RoleNames.Empleador, true)]
    [InlineData(PolicyNames.EmpleadorOAdmin, RoleNames.Administrador, true)]
    [InlineData(PolicyNames.EmpleadorOAdmin, RoleNames.Estudiante, false)]
    [InlineData(PolicyNames.Autenticado, RoleNames.Estudiante, true)]
    [InlineData(PolicyNames.Autenticado, RoleNames.Empleador, true)]
    [InlineData(PolicyNames.Autenticado, RoleNames.Administrador, true)]
    [InlineData(PolicyNames.Autenticado, null, false)]
    public async Task Policy_WithRole_ReturnsExpectedResult(string policy, string? role, bool expected)
    {
        using var scope = factory.Services.CreateScope();
        var authorization = scope.ServiceProvider.GetRequiredService<IAuthorizationService>();
        var identity = new ClaimsIdentity(
            role is null ? [] : [new Claim(ClaimTypes.Role, role)],
            role is null ? null : "Test");
        var principal = new ClaimsPrincipal(identity);

        var result = await authorization.AuthorizeAsync(principal, policy);

        Assert.Equal(expected, result.Succeeded);
    }
}
