using System.Net;
using System.Security.Claims;
using System.Text.Encodings.Web;
using FluentAssertions;
using Kyberware.Api.Authentication;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Kyberware.IntegrationTests.Security;

/// <summary>
/// Audit testy resource-server gate (ADR-0006, ADR-0019): pri vypnutej auth beží API anonymne;
/// pri zapnutej musí byť každá cesta bez explicitného <c>[AllowAnonymous]</c> za prihlásením
/// (FallbackPolicy = RequireAuthenticatedUser) — platí aj pre úplne nenamapované cesty (ASP.NET
/// Core aplikuje FallbackPolicy aj keď nenájde endpoint). Gate sa testuje cez in-memory
/// <see cref="TestServer"/> so stub schémou — overuje rovnaký autorizačný invariant ako
/// produkcia, bez reálnej Entra/OIDC.
/// </summary>
public sealed class LoginGateTests
{
    [Fact]
    public void Auth_disabled_registers_no_gate()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Authentication:Enabled"] = "false",
            })
            .Build();

        var enabled = new ServiceCollection().AddKyberwareAuthentication(configuration);

        enabled.Should().BeFalse("pri Enabled=false sa auth neregistruje a API beží anonymne");
    }

    [Fact]
    public async Task Health_is_anonymous_even_with_gate()
    {
        using var host = await StartGatedHostAsync();
        using var client = host.GetTestServer().CreateClient();

        using var response = await client.GetAsync(new Uri("/api/v1/health", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Protected_page_requires_authentication()
    {
        using var host = await StartGatedHostAsync();
        using var client = host.GetTestServer().CreateClient();

        using var response = await client.GetAsync(new Uri("/", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized, "neprihlásený používateľ sa nesmie dostať na chránenú stránku");
    }

    [Fact]
    public async Task Protected_page_returns_200_when_authenticated()
    {
        using var host = await StartGatedHostAsync();
        using var client = host.GetTestServer().CreateClient();

        var request = new HttpRequestMessage(HttpMethod.Get, new Uri("/", UriKind.Relative));
        request.Headers.Add("X-Test-User", "tester");
        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    // Pipeline s rovnakým gate invariantom ako produkcia (FallbackPolicy = RequireAuthenticatedUser),
    // ale so stub schémou „Test" namiesto OIDC — netreba reálnu Entra registráciu.
    private static async Task<IHost> StartGatedHostAsync()
    {
        return await new HostBuilder()
            .ConfigureWebHost(web =>
            {
                web
                    .UseTestServer()
                    .ConfigureServices(services =>
                    {
                        services.AddRouting();
                        services.AddAuthentication("Test")
                            .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>("Test", _ => { });
                        services.AddAuthorization(authz =>
                        {
                            var requireAuthenticated = new AuthorizationPolicyBuilder("Test")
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
                            endpoints.MapGet("/api/v1/health", () => Results.Ok("ok")).AllowAnonymous();
                            endpoints.MapFallback(() => Results.Ok());
                        });
                    });
            })
            .StartAsync();
    }

    private sealed class TestAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        public TestAuthHandler(
            IOptionsMonitor<AuthenticationSchemeOptions> options,
            ILoggerFactory logger,
            UrlEncoder encoder)
            : base(options, logger, encoder)
        {
        }

        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (!Request.Headers.ContainsKey("X-Test-User"))
            {
                return Task.FromResult(AuthenticateResult.NoResult());
            }

            var identity = new ClaimsIdentity(new[] { new Claim(ClaimTypes.Name, "tester") }, Scheme.Name);
            var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name);
            return Task.FromResult(AuthenticateResult.Success(ticket));
        }
    }
}
