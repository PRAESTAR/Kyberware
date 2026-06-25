using Kyberware.Core.Mcp;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Kyberware.Hosting;

/// <summary>
/// Edge seam MCP (ADR-0014) — pozoruje každý HTTP request a hlási ho jadru. Pri
/// <see cref="McpMode.Off"/> sa middleware **vôbec nepridá** (skutočne nulová réžia). Vo fáze F1
/// (Passive) iba zaznamenáva (žiadne blokovanie, nula vplyvu na odpoveď).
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
            // Korelácia pre celý reťazec seamov (z TraceIdentifier).
            McpExecutionContext.CorrelationId = context.TraceIdentifier;

            await next().ConfigureAwait(false);

            // Pozorovanie na výstupe (poznáme finálny status). Bez PII — len metóda, cesta, status.
            var signal = new McpSignal(
                OccurredAtUtc: DateTimeOffset.UtcNow,
                Seam: McpSeam.Edge,
                Action: $"{context.Request.Method} {context.Request.Path}",
                Outcome: context.Response.StatusCode.ToString(),
                RiskScore: 0,
                CorrelationId: context.TraceIdentifier);

            // F1: pozoruje, nezasahuje (rozhodnutie sa zatiaľ nevynucuje). Audit nech prebehne aj
            // pri abortovanom requeste → CancellationToken.None.
            await governor.EvaluateAsync(signal, CancellationToken.None).ConfigureAwait(false);
        });
    }
}
