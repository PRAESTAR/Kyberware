using System.Net;
using FluentAssertions;
using Kyberware.Hosting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Kyberware.IntegrationTests.Security;

/// <summary>
/// Audit (security) testy pre zdieľaný hardening z <c>Kyberware.Hosting</c> (ADR-0008).
/// Bežia cez in-memory <see cref="TestServer"/> — bez Dockeru a bez bootovania celej app.
/// </summary>
public sealed class HardeningTests
{
    private static async Task<IHost> StartHostAsync(int permitLimit = 1000)
    {
        return await new HostBuilder()
            .ConfigureWebHost(webBuilder =>
            {
                webBuilder
                    .UseTestServer()
                    .ConfigureServices(services =>
                    {
                        services.AddRouting();
                        services.AddKyberwareRateLimiting(permitLimit: permitLimit, windowSeconds: 60);
                    })
                    .Configure(app =>
                    {
                        app.UseKyberwareSecurityHeaders();
                        app.UseRouting();
                        app.UseRateLimiter();
                        app.UseEndpoints(endpoints => endpoints.MapGet("/", () => "ok"));
                    });
            })
            .StartAsync();
    }

    private static string? HeaderValue(HttpResponseMessage response, string name)
    {
        if (response.Headers.TryGetValues(name, out var values))
        {
            return values.FirstOrDefault();
        }

        if (response.Content.Headers.TryGetValues(name, out var contentValues))
        {
            return contentValues.FirstOrDefault();
        }

        return null;
    }

    [Fact]
    public async Task Response_carries_required_security_headers()
    {
        using var host = await StartHostAsync();
        using var client = host.GetTestServer().CreateClient();

        using var response = await client.GetAsync(new Uri("/", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        HeaderValue(response, "X-Content-Type-Options").Should().Be("nosniff");
        HeaderValue(response, "X-Frame-Options").Should().Be("DENY");
        HeaderValue(response, "Referrer-Policy").Should().Be("no-referrer");
        HeaderValue(response, "Content-Security-Policy").Should().NotBeNullOrEmpty();
        HeaderValue(response, "Permissions-Policy").Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task RateLimiter_returns_429_after_limit_exceeded()
    {
        using var host = await StartHostAsync(permitLimit: 2);
        using var client = host.GetTestServer().CreateClient();

        var statuses = new List<HttpStatusCode>();
        for (var i = 0; i < 4; i++)
        {
            using var response = await client.GetAsync(new Uri("/", UriKind.Relative));
            statuses.Add(response.StatusCode);
        }

        statuses.Should().Contain(HttpStatusCode.TooManyRequests);
    }
}
