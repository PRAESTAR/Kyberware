using System.Net;
using FluentAssertions;
using Kyberware.Api.Authentication;
using Kyberware.Core.Mcp;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Kyberware.IntegrationTests.Security;

/// <summary>
/// Audit test výnimiek MCP edge seamu (ADR-0014) proti reálnemu hostiteľovi: počas lockdownu musí
/// ostať dosiahnuteľný control plane (inak sa lockdown nedá zrušiť — human-in-the-loop) aj health
/// liveness (inak IIS recykluje zdravý app pool). Chráni verzované cesty pred regresiou pri budúcej
/// migrácii ciest (presne to sa stalo pri ADR-0019: výnimky ostali na /api/admin/*).
/// </summary>
public sealed class McpLockdownExemptionTests
{
    [Fact]
    public async Task Lockdown_blokuje_bezne_cesty_ale_control_plane_a_health_ostavaju_dosiahnutelne()
    {
        using var factory = new WebApplicationFactory<AuthenticationOptions>()
            .WithWebHostBuilder(builder => builder.UseEnvironment(Environments.Development));

        var controlState = factory.Services.GetRequiredService<IMcpControlState>();
        controlState.IsLockedDown = true;
        try
        {
            using var client = factory.CreateClient();

            using var blocked = await client.GetAsync(new Uri("/api/v1/admin/info", UriKind.Relative));
            blocked.StatusCode.Should().Be(HttpStatusCode.Forbidden,
                "lockdown blokuje bežné cesty (403)");

            using var health = await client.GetAsync(new Uri("/api/v1/health", UriKind.Relative));
            health.StatusCode.Should().Be(HttpStatusCode.OK,
                "liveness musí fungovať aj počas lockdownu (IIS probe nesmie recyklovať app pool)");

            using var control = await client.GetAsync(new Uri("/api/v1/admin/mcp/control/status", UriKind.Relative));
            control.StatusCode.Should().Be(HttpStatusCode.Unauthorized,
                "control plane musí byť dosiahnuteľný (401 = došiel až na master-heslo gate) — inak sa lockdown nedá zrušiť");
        }
        finally
        {
            controlState.IsLockedDown = false;
        }
    }
}
