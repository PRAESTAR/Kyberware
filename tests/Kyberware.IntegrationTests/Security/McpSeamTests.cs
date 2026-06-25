using System.Net;
using FluentAssertions;
using Kyberware.Core.Mcp;
using Kyberware.Hosting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Kyberware.IntegrationTests.Security;

/// <summary>
/// Audit (security) testy edge seamu MCP (ADR-0014). Invariant fázy F1: <c>Passive</c> request
/// **pozoruje, ale nemení odpoveď** (nula vplyvu); <c>Off</c> je no-op. Cez in-memory TestServer.
/// </summary>
public sealed class McpSeamTests
{
    private static async Task<IHost> StartHostAsync(McpMode mode)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Mcp:Mode"] = mode.ToString() })
            .Build();

        return await new HostBuilder()
            .ConfigureWebHost(webBuilder =>
            {
                webBuilder
                    .UseTestServer()
                    .ConfigureServices(services =>
                    {
                        services.AddRouting();
                        services.AddLogging();
                        services.AddKyberwareMcpCore(configuration);
                    })
                    .Configure(app =>
                    {
                        app.UseKyberwareMcp();
                        app.UseRouting();
                        app.UseEndpoints(endpoints => endpoints.MapGet("/", () => "ok"));
                    });
            })
            .StartAsync();
    }

    [Fact]
    public async Task Passive_pozoruje_ale_nemeni_odpoved()
    {
        using var host = await StartHostAsync(McpMode.Passive);
        using var client = host.GetTestServer().CreateClient();

        host.Services.GetRequiredService<IMcpGovernor>().IsEnabled.Should().BeTrue();

        using var response = await client.GetAsync(new Uri("/", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.OK, "F1 Passive nesmie zasahovať do odpovede");
        (await response.Content.ReadAsStringAsync()).Should().Be("ok");
    }

    [Fact]
    public async Task Off_je_noop()
    {
        using var host = await StartHostAsync(McpMode.Off);
        using var client = host.GetTestServer().CreateClient();

        host.Services.GetRequiredService<IMcpGovernor>().IsEnabled.Should().BeFalse();

        using var response = await client.GetAsync(new Uri("/", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
