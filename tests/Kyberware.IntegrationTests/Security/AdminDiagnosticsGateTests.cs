using System.Net;
using FluentAssertions;
using Kyberware.Web.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Hosting;

namespace Kyberware.IntegrationTests.Security;

/// <summary>
/// Audit testy diagnostických admin endpointov proti **reálnemu** hostiteľovi Kyberware.Web
/// (WebApplicationFactory, skutočný Program.cs pipeline). Invarianty:
/// (1) v Development bez auth sú diagnostiky anonymne **funkčné** — 200 + dáta, nie 500
///     (regresia: authorization metadáta na endpointe bez UseAuthorization middleware);
/// (2) v produkcii bez auth sa diagnostiky **nemapujú** — fallback vráti prázdne telo,
///     žiadny únik configu/buildu/stavu MCP.
/// </summary>
public sealed class AdminDiagnosticsGateTests
{
    // Marker typ z Kyberware.Web assembly — trieda Program existuje vo Web aj Api hoste,
    // takže WebApplicationFactory<Program> by bola nejednoznačná referencia (a endpointy sú statické).
    private static WebApplicationFactory<AuthenticationOptions> CreateFactory(string environment) =>
        new WebApplicationFactory<AuthenticationOptions>()
            .WithWebHostBuilder(builder => builder.UseEnvironment(environment));

    [Theory]
    [InlineData("/api/admin/info")]
    [InlineData("/api/admin/configuration")]
    [InlineData("/api/admin/mcp")]
    public async Task Development_bez_auth_diagnostika_je_funkcna(string path)
    {
        using var factory = CreateFactory(Environments.Development);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri(path, UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.OK,
            "diagnostika musí v Development bežať anonymne (lokálny vývoj bez SSO), nie padať na 500");
        (await response.Content.ReadAsStringAsync()).Should().NotBeNullOrWhiteSpace(
            "endpoint má vrátiť dáta, nie prázdny fallback");
    }

    [Theory]
    [InlineData("/api/admin/info")]
    [InlineData("/api/admin/configuration")]
    [InlineData("/api/admin/mcp")]
    public async Task Produkcia_bez_auth_diagnostika_sa_nemapuje(string path)
    {
        using var factory = CreateFactory(Environments.Production);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri(path, UriKind.Relative));

        // Nenamapovaná cesta spadne do prázdneho fallbacku — podstatné je, že NEuniknú žiadne dáta.
        (await response.Content.ReadAsStringAsync()).Should().BeEmpty(
            "v produkcii s vypnutou auth nesmie diagnostika vrátiť žiadne dáta");
    }
}
