using FluentAssertions;
using Kyberware.Api.Authentication;
using Kyberware.Hosting;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Kyberware.IntegrationTests.Security;

/// <summary>
/// Audit test: control plane MCP musí byť priviazaný na concurrency politiku. Overenie master hesla
/// je **Argon2id** (memory-hard, 64 MB na výpočet) na **anonymnom** endpointe (mimo SSO, ADR-0014),
/// takže bez stropu súbežnosti by distribuovaný útok (veľa IP × zlé heslo) vyrobil desiatky GB
/// alokácií a zhodil proces — globálny per-IP limiter ohraničuje len rýchlosť jednej adresy.
/// <para>
/// Test kontroluje **metadáta endpointu v reálnom Program.cs pipeline**, nie správanie pod záťažou:
/// <c>RequireRateLimiting</c> bez <c>UseRateLimiter</c> nič nevynúti a **ticho neurobí nič** (na rozdiel
/// od authorization, ktoré vyhodí výnimku). Odstránenie politiky by tak prešlo bez povšimnutia.
/// </para>
/// </summary>
public sealed class McpControlPlaneRateLimitTests
{
    [Theory]
    [InlineData("/api/v1/admin/mcp/control/status")]
    [InlineData("/api/v1/admin/mcp/control/mode")]
    [InlineData("/api/v1/admin/mcp/control/lockdown")]
    public void Control_plane_endpointy_maju_priviazanu_concurrency_politiku(string route)
    {
        using var factory = new WebApplicationFactory<AuthenticationOptions>()
            .WithWebHostBuilder(builder => builder.UseEnvironment(Environments.Production));

        var endpoints = factory.Services.GetRequiredService<EndpointDataSource>().Endpoints;
        var endpoint = endpoints
            .OfType<RouteEndpoint>()
            .SingleOrDefault(e => string.Equals(e.RoutePattern.RawText, route, StringComparison.OrdinalIgnoreCase));

        endpoint.Should().NotBeNull($"control plane cesta {route} musí byť namapovaná aj v produkcii (break-glass)");

        var rateLimiting = endpoint!.Metadata.GetMetadata<EnableRateLimitingAttribute>();
        rateLimiting.Should().NotBeNull(
            "bez politiky by anonymné Argon2id hashovanie nemalo strop súbežnosti (memory DoS)");
        rateLimiting!.PolicyName.Should().Be(RateLimitingExtensions.McpControlPolicy);
    }
}
