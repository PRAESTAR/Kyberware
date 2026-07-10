using System.Globalization;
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

    /// <summary>IPv6 s scope id sa zmestí do 64 znakov (45 + "%4294967295").</summary>
    private const int MaxIpChars = 64;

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
            var subjectKey = SubjectKeyOf(context);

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
                Action: string.Concat(context.Request.Method, " ", context.Request.Path.Value),
                Outcome: OutcomeOf(context.Response.StatusCode),
                RiskScore: 0,
                CorrelationId: context.TraceIdentifier,
                SubjectKey: subjectKey);

            await governor.EvaluateAsync(signal, CancellationToken.None).ConfigureAwait(false);
        });
    }

    /// <summary>
    /// Pseudonymizuje klientsku IP bez alokácie medzireťazca — <see cref="System.Net.IPAddress"/> sa
    /// naformátuje priamo do zásobníka (<c>ToString()</c> by alokoval reťazec na každom requeste).
    /// </summary>
    private static string? SubjectKeyOf(HttpContext context)
    {
        var address = context.Connection.RemoteIpAddress;
        if (address is null)
        {
            return null;
        }

        Span<char> buffer = stackalloc char[MaxIpChars];
        return address.TryFormat(buffer, out var written)
            ? McpSubjectKey.From(buffer[..written])
            : McpSubjectKey.From(address.ToString());
    }

    /// <summary>
    /// Bežné stavové kódy ako literály (internované, nulová alokácia) — <c>int.ToString()</c> by
    /// alokoval reťazec na každom requeste.
    /// </summary>
    private static string OutcomeOf(int statusCode) => statusCode switch
    {
        200 => "200",
        201 => "201",
        202 => "202",
        204 => "204",
        301 => "301",
        302 => "302",
        304 => "304",
        400 => "400",
        401 => "401",
        403 => "403",
        404 => "404",
        405 => "405",
        409 => "409",
        422 => "422",
        429 => "429",
        500 => "500",
        502 => "502",
        503 => "503",
        _ => statusCode.ToString(CultureInfo.InvariantCulture),
    };
}
