using System.Net;
using FluentAssertions;
using Kyberware.Api.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Hosting;

namespace Kyberware.IntegrationTests.Security;

/// <summary>
/// Audit testy diagnostických admin endpointov proti **reálnemu** hostiteľovi Kyberware.Api
/// (WebApplicationFactory, skutočný Program.cs pipeline; ADR-0019 — presunuté z bývalého
/// Kyberware.Web). Invarianty:
/// (1) v Development bez auth sú diagnostiky anonymne **funkčné** — 200 + dáta, nie 500
///     (regresia: authorization metadáta na endpointe bez UseAuthorization middleware);
/// (2) v produkcii bez auth sa diagnostiky **nemapujú** — 404, žiadny únik
///     configu/buildu/stavu MCP.
/// </summary>
public sealed class AdminDiagnosticsGateTests
{
    // Marker typ z Kyberware.Api assembly (trieda Program je zdieľaná/nejednoznačná pre
    // WebApplicationFactory<Program>, keďže je partial a interná v hostiteľskom projekte).
    private static WebApplicationFactory<AuthenticationOptions> CreateFactory(string environment) =>
        new WebApplicationFactory<AuthenticationOptions>()
            .WithWebHostBuilder(builder => builder.UseEnvironment(environment));

    [Theory]
    [InlineData("/api/v1/admin/info")]
    [InlineData("/api/v1/admin/configuration")]
    [InlineData("/api/v1/admin/mcp")]
    [InlineData("/api/v1/admin/users")]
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
    [InlineData("/api/v1/admin/info")]
    [InlineData("/api/v1/admin/configuration")]
    [InlineData("/api/v1/admin/mcp")]
    [InlineData("/api/v1/admin/users")]
    public async Task Produkcia_bez_auth_diagnostika_sa_nemapuje(string path)
    {
        using var factory = CreateFactory(Environments.Production);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri(path, UriKind.Relative));

        // Kyberware.Api nemá (na rozdiel od bývalého Web) univerzálny MapFallback — nenamapovaná
        // cesta padne na štandardné 404 smerovania. Podstatné je, že NEuniknú žiadne dáta.
        response.StatusCode.Should().Be(HttpStatusCode.NotFound,
            "v produkcii s vypnutou auth sa diagnostika nemapuje vôbec");
        (await response.Content.ReadAsStringAsync()).Should().NotContain("mode",
            "žiadne dáta configu/MCP nesmú uniknúť ani v tele 404 odpovede");
    }
}
