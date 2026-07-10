using System.Net;
using FluentAssertions;
using Kyberware.Api.Endpoints;
using Kyberware.Core.Mcp;
using Kyberware.Security.Passwords;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Kyberware.IntegrationTests.Security;

/// <summary>
/// Audit test doktríny „control plane MCP je mimo SSO" (ADR-0014): so zapnutým auth gate-om
/// (FallbackPolicy = RequireAuthenticatedUser, rovnaký invariant ako produkcia — viď
/// <see cref="LoginGateTests"/>) musí control plane fungovať len s master heslom, **bez**
/// prihlásenia — strážca nesmie závisieť od stráženého IdP (break-glass aj keď je Entra dole).
/// Bez explicitného <c>AllowAnonymous</c> na skupine by fallback policy vrátila 401 ešte pred
/// master-heslo gate-om. Používa **reálne** <see cref="AdminMcpControlEndpoints"/> mapovanie.
/// </summary>
public sealed class McpControlPlaneSsoExemptionTests
{
    private const string MasterPassword = "test-master-heslo-123";

    [Fact]
    public async Task Control_plane_funguje_s_master_heslom_bez_prihlasenia_aj_so_zapnutym_gate()
    {
        using var host = await StartGatedHostAsync();
        using var client = host.GetTestServer().CreateClient();

        // Sanita: gate je v tomto hoste naozaj aktívny — bežná admin cesta bez prihlásenia = 401.
        using var gated = await client.GetAsync(new Uri("/api/v1/admin/ine", UriKind.Relative));
        gated.StatusCode.Should().Be(HttpStatusCode.Unauthorized,
            "FallbackPolicy musí chrániť bežné cesty (inak by 200 na control plane nič nedokazovalo)");

        var request = new HttpRequestMessage(
            HttpMethod.Get, new Uri("/api/v1/admin/mcp/control/status", UriKind.Relative));
        request.Headers.Add("X-Mcp-Master", MasterPassword);
        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK,
            "control plane je zámerne mimo SSO — master heslo stačí, prihlásenie sa nesmie vyžadovať (break-glass)");
    }

    [Fact]
    public async Task Nespravne_master_heslo_odmietne_vlastny_gate_control_plane()
    {
        using var host = await StartGatedHostAsync();
        using var client = host.GetTestServer().CreateClient();

        var request = new HttpRequestMessage(
            HttpMethod.Get, new Uri("/api/v1/admin/mcp/control/status", UriKind.Relative));
        request.Headers.Add("X-Mcp-Master", "zle-heslo");
        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized,
            "AllowAnonymous obchádza len SSO gate — master-heslo gate control plane ostáva v plnej sile");
    }

    // Pipeline s produkčným gate invariantom (FallbackPolicy) + reálnym MCP jadrom a reálnym
    // mapovaním control plane endpointov; stub schéma nikdy nikoho neprihlási (Entra „je dole").
    private static async Task<IHost> StartGatedHostAsync()
    {
        var verifier = new Argon2idPasswordHasher().Hash(MasterPassword);
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Mcp:Mode"] = "Passive",
                ["Mcp:Control:Verifier"] = verifier,
            })
            .Build();

        return await new HostBuilder()
            .ConfigureWebHost(web =>
            {
                web
                    .UseTestServer()
                    .ConfigureServices(services =>
                    {
                        services.AddRouting();
                        services.AddLogging();
                        services.AddKyberwareMcpCore(configuration);
                        services.AddSingleton<IPasswordHasher, Argon2idPasswordHasher>();
                        services.AddAuthentication("Nikto")
                            .AddScheme<AuthenticationSchemeOptions, NobodyAuthHandler>("Nikto", _ => { });
                        services.AddAuthorization(authz =>
                        {
                            var requireAuthenticated = new AuthorizationPolicyBuilder("Nikto")
                                .RequireAuthenticatedUser()
                                .Build();
                            authz.DefaultPolicy = requireAuthenticated;
                            authz.FallbackPolicy = requireAuthenticated;
                        });
                    })
                    .Configure(app =>
                    {
                        app.UseRouting();
                        app.UseAuthentication();
                        app.UseAuthorization();
                        app.UseEndpoints(endpoints =>
                        {
                            var adminGroup = endpoints.MapGroup("/api/v1/admin");
                            adminGroup.MapAdminMcpControlEndpoints();
                            adminGroup.MapGet("/ine", () => Results.Ok("chranene"));
                        });
                    });
            })
            .StartAsync();
    }

    /// <summary>Schéma, ktorá nikdy nikoho neprihlási — simuluje nedostupný/odmietajúci IdP.</summary>
    private sealed class NobodyAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        public NobodyAuthHandler(
            Microsoft.Extensions.Options.IOptionsMonitor<AuthenticationSchemeOptions> options,
            Microsoft.Extensions.Logging.ILoggerFactory logger,
            System.Text.Encodings.Web.UrlEncoder encoder)
            : base(options, logger, encoder)
        {
        }

        protected override Task<AuthenticateResult> HandleAuthenticateAsync() =>
            Task.FromResult(AuthenticateResult.NoResult());
    }
}
