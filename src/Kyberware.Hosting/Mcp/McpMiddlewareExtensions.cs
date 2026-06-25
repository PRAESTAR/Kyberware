using Kyberware.Core.Mcp;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Kyberware.Hosting;

/// <summary>
/// Edge seam MCP (ADR-0014). Pri <see cref="McpMode.Off"/> sa middleware **vôbec nepridá**.
/// IN-fáza (F3): pred spracovaním skontroluje baseline subjektu (hash IP) — v Active pri prekročení
/// prahu request **throttle-ne** (429). OUT-fáza (F1/F2): pozoruje request, vyhodnotí pravidlá a
/// aktualizuje baseline. V Passive sa nič nevynucuje (len pozorovanie/odporúčania).
/// </summary>
public static class McpMiddlewareExtensions
{
    public static IApplicationBuilder UseKyberwareMcp(this IApplicationBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        var governor = app.ApplicationServices.GetRequiredService<IMcpGovernor>();

        // Off → middleware sa nepridá (nulová réžia na hot-path).
        if (!governor.IsEnabled)
        {
            return app;
        }

        return app.Use(async (context, next) =>
        {
            McpExecutionContext.CorrelationId = context.TraceIdentifier;

            // Pseudonymný kľúč subjektu (hash IP, bez PII) pre baseline.
            var subjectKey = McpSubjectKey.From(context.Connection.RemoteIpAddress?.ToString());

            // IN: pre-screen baseline. V Active sa pri prekročení prahu request throttle-ne (429).
            var screen = await governor.ScreenAsync(subjectKey, context.RequestAborted).ConfigureAwait(false);
            if (!screen.Allowed)
            {
                // F4: Block → 403 (hard, per-subjekt, reverzibilné); inak Throttle → 429.
                context.Response.StatusCode = screen.Action == McpAction.Block
                    ? StatusCodes.Status403Forbidden
                    : StatusCodes.Status429TooManyRequests;
                return;
            }

            await next().ConfigureAwait(false);

            // OUT: pozoruj + skóruj + aktualizuj baseline (bez PII — len metóda, cesta, status).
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
