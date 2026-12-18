using System.Net;
using System.Net.Http.Headers;

namespace Puente.Api.Tests;

public sealed class AuthenticationTests(PuenteApiFactory factory) : IClassFixture<PuenteApiFactory>
{
    [Theory]
    [InlineData("GET", "/api/v1/students/me")]
    [InlineData("GET", "/api/v1/employers/me")]
    [InlineData("GET", "/api/v1/offers/mine")]
    [InlineData("GET", "/api/v1/connections")]
    [InlineData("GET", "/api/v1/proposals")]
    [InlineData("GET", "/api/v1/notifications")]
    [InlineData("GET", "/api/v1/admin/stats")]
    [InlineData("GET", "/api/v1/users/00000000-0000-0000-0000-000000000001/reputation")]
    public async Task ProtectedEndpoint_WithoutToken_ReturnsUnauthorized(string method, string path)
    {
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(new HttpMethod(method), path);

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("malformed")]
    [InlineData("expired")]
    [InlineData("wrong-key")]
    [InlineData("wrong-issuer")]
    [InlineData("wrong-audience")]
    public async Task ProtectedEndpoint_WithInvalidToken_ReturnsUnauthorized(string tokenKind)
    {
        using var client = factory.CreateClient();
        var token = tokenKind == "malformed" ? "esto-no-es-un-jwt" : factory.CreateInvalidToken(tokenKind);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await client.GetAsync("/api/v1/employers/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task PublicEndpoint_WithoutToken_ReturnsOk()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
