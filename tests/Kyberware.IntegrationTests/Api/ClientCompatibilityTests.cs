using System.Net;
using FluentAssertions;
using Kyberware.Api.ClientCompatibility;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Kyberware.IntegrationTests.Api;

/// <summary>
/// Audit testy kompatibility natívneho klienta s API (ADR-0019 bod 4) — klient posiela svoju
/// verziu v hlavičke <c>X-Client-Version</c>; staršia než <c>Client:MinSupportedVersion</c>
/// dostane jasné <c>426 Upgrade Required</c> namiesto tichého zlyhania. Bez konfigurovanej
/// minimálnej verzie je kontrola vypnutá; bez hlavičky sa nedotýka volania vôbec.
/// </summary>
public sealed class ClientCompatibilityTests
{
    private static async Task<IHost> StartHostAsync(string? minSupportedVersion)
    {
        return await new HostBuilder()
            .ConfigureWebHost(webBuilder =>
            {
                webBuilder
                    .UseTestServer()
                    .ConfigureServices(services => services.AddRouting())
                    .Configure(app =>
                    {
                        app.UseKyberwareClientCompatibility(minSupportedVersion);
                        app.UseRouting();
                        app.UseEndpoints(endpoints => endpoints.MapGet("/", () => "ok"));
                    });
            })
            .StartAsync();
    }

    [Fact]
    public async Task Bez_nastavenej_minimalnej_verzie_kontrola_neblokuje()
    {
        using var host = await StartHostAsync(minSupportedVersion: null);
        using var client = host.GetTestServer().CreateClient();

        var request = new HttpRequestMessage(HttpMethod.Get, new Uri("/", UriKind.Relative));
        request.Headers.Add("X-Client-Version", "0.1.0");
        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK, "kontrola je vypnutá, kým MinSupportedVersion nie je nastavená");
    }

    [Fact]
    public async Task Bez_hlavicky_kontrola_nezasahuje()
    {
        using var host = await StartHostAsync(minSupportedVersion: "1.5.0");
        using var client = host.GetTestServer().CreateClient();

        using var response = await client.GetAsync(new Uri("/", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.OK,
            "volania bez X-Client-Version (napr. server-to-server integrácie) nie sú ovplyvnené");
    }

    [Fact]
    public async Task Starsi_klient_dostane_426_Upgrade_Required()
    {
        using var host = await StartHostAsync(minSupportedVersion: "1.5.0");
        using var client = host.GetTestServer().CreateClient();

        var request = new HttpRequestMessage(HttpMethod.Get, new Uri("/", UriKind.Relative));
        request.Headers.Add("X-Client-Version", "1.4.9");
        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be((HttpStatusCode)426, "starší klient musí dostať jasné upozornenie, nie tiché zlyhanie");
        var body = await response.Content.ReadAsStringAsync();
        body.Should().Contain("client_upgrade_required").And.Contain("1.5.0");
    }

    [Theory]
    [InlineData("1.4.9+abc123")]      // deterministický build pripája build metadáta (+<sha>)
    [InlineData("1.4.9-rc.1+abc123")] // pred-vydanie aj s metadátami
    public async Task Starsi_klient_s_build_metadatami_tiez_dostane_426(string clientVersion)
    {
        using var host = await StartHostAsync(minSupportedVersion: "1.5.0");
        using var client = host.GetTestServer().CreateClient();

        var request = new HttpRequestMessage(HttpMethod.Get, new Uri("/", UriKind.Relative));
        request.Headers.Add("X-Client-Version", clientVersion);
        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be((HttpStatusCode)426,
            "build metadáta nesmú rozbiť parsovanie verzie — inak by gate ticho prepustil aj nepodporovaného klienta");
    }

    [Theory]
    [InlineData("1.5.0")]
    [InlineData("2.0.0")]
    [InlineData("1.5.0-rc.1")]
    [InlineData("1.5.0+abc123")]
    public async Task Rovnaka_alebo_novsia_verzia_prejde(string clientVersion)
    {
        using var host = await StartHostAsync(minSupportedVersion: "1.5.0");
        using var client = host.GetTestServer().CreateClient();

        var request = new HttpRequestMessage(HttpMethod.Get, new Uri("/", UriKind.Relative));
        request.Headers.Add("X-Client-Version", clientVersion);
        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
