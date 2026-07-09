using Kyberware.Core.Mcp;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Kyberware.Hosting;

/// <summary>
/// Edge seam MCP (ADR-0014). **Vždy zapojené** (kvôli beh-time prepínaniu režimu a lockdownu cez
/// control plane), ale pri <see cref="McpMode.Off"/> a bez lockdownu okamžite prepúšťa (nulová réžia).
/// IN-fáza: screen baseline/lockdown — v Active throttle (429) / block (403), lockdown blokuje všetko.
/// OUT-fáza: pozorovanie (bez PII). **Control plane** (`/api/v1/admin/mcp/control`) a **health**
/// (`/api/v1/health`) sú vyňaté z vynucovania, aby sa dal lockdown zrušiť a fungovala liveness.
/// </summary>
public static class McpMiddlewareExtensions
{
    // Verzované cesty podľa ADR-0016/ADR-0019 — musia sedieť s mapovaním v Kyberware.Api/Program.cs
    // (kryté audit testom McpLockdownExemptionTests, aby ich prípadná ďalšia migrácia neminula).
    private static readonly string[] ExemptPaths =
    [
        "/api/v1/admin/mcp/control",
        "/api/v1/health",
    ];

    public static IApplicationBuilder UseKyberwareMcp(this IApplicationBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        var governor = app.ApplicationServices.GetRequiredService<IMcpGovernor>();

        return app.Use(async (context, next) =>
        {
            // Fast path: MCP vypnuté a žiadny lockdown → žiadna réžia.
            if (!governor.IsEnabled && !governor.IsLockedDown)
            {
                await next().ConfigureAwait(false);
                return;
            }

            McpExecutionContext.CorrelationId = context.TraceIdentifier;
            var subjectKey = McpSubjectKey.From(context.Connection.RemoteIpAddress?.ToString());

            // Control plane a health sú vyňaté z vynucovania (lockdown sa musí dať zrušiť; liveness).
            var exempt = false;
            foreach (var path in ExemptPaths)
            {
                if (context.Request.Path.StartsWithSegments(path))
                {
                    exempt = true;
                    break;
                }
            }

            if (!exempt)
            {
                var screen = await governor.ScreenAsync(subjectKey, context.RequestAborted).ConfigureAwait(false);
                if (!screen.Allowed)
                {
                    context.Response.StatusCode = screen.Action == McpAction.Block
                        ? StatusCodes.Status403Forbidden
                        : StatusCodes.Status429TooManyRequests;
                    return;
                }
            }

            await next().ConfigureAwait(false);

            var signal = new McpSignal(
                OccurredAtUtc: DateTimeOffset.UtcNow,
                Seam: McpSeam.Edge,
                Action: $"{context.Request.Method} {context.Request.Path}",
                Outcome: context.Response.StatusCode.ToString(),
                RiskScore: 0,
                CorrelationId: context.TraceIdentifier,
                SubjectKey: subjectKey);

            await governor.EvaluateAsync(signal, CancellationToken.None).ConfigureAwait(false);
        });
    }
}
