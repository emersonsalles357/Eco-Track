using System.Net;
using System.Net.Http.Headers;
using EcoTrack.API.Models;

namespace EcoTrack.Tests.Integration;

public sealed class ProtectedEndpointsIntegrationTests : IClassFixture<EcoTrackApiFactory>
{
    private readonly EcoTrackApiFactory _factory;

    public ProtectedEndpointsIntegrationTests(EcoTrackApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Status_IsPublic_ReturnsHttp200()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/status");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData("/api/alertas")]
    [InlineData("/api/coletas")]
    [InlineData("/api/indicadores")]
    [InlineData("/api/pontos-coleta")]
    [InlineData("/api/residuos")]
    [InlineData("/api/tipos-residuo")]
    public async Task Get_WithAdminToken_ReturnsHttp200(string route)
    {
        var client = CreateAuthenticatedClient(PerfilUsuario.Admin);

        var response = await client.GetAsync(route);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData("GET", "/api/alertas")]
    [InlineData("GET", "/api/coletas")]
    [InlineData("GET", "/api/indicadores")]
    [InlineData("GET", "/api/pontos-coleta")]
    [InlineData("GET", "/api/residuos")]
    [InlineData("GET", "/api/tipos-residuo")]
    [InlineData("POST", "/api/coletas")]
    [InlineData("POST", "/api/residuos")]
    [InlineData("PATCH", "/api/alertas/1/resolver")]
    public async Task ProtectedEndpoint_WithoutToken_ReturnsHttp401(string method, string route)
    {
        var client = _factory.CreateClient();
        using var request = new HttpRequestMessage(new HttpMethod(method), route);

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ProtectedEndpoint_WithMalformedToken_ReturnsHttp401()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "token.invalido.assinatura");

        var response = await client.GetAsync("/api/alertas");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Resolver_WithOperadorToken_ReturnsHttp403ProblemDetails()
    {
        var client = CreateAuthenticatedClient(PerfilUsuario.Operador);

        var response = await client.PatchAsync("/api/alertas/1/resolver", content: null);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Resolver_WithAdminToken_PassesAuthorization()
    {
        var client = CreateAuthenticatedClient(PerfilUsuario.Admin);

        var response = await client.PatchAsync("/api/alertas/1/resolver", content: null);

        // Base vazia: a autorização é aprovada e o domínio responde 404 (alerta inexistente).
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private HttpClient CreateAuthenticatedClient(PerfilUsuario perfil)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _factory.IssueToken(perfil));
        return client;
    }
}