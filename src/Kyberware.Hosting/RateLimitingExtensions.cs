using System.Net;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.DependencyInjection;

namespace Kyberware.Hosting;

/// <summary>
/// Zdieľaný rate limiting pre hostiteľov Kyberware (viď ADR-0008). Globálny per-IP
/// fixed-window limiter chráni pred hrubým brute-force / DoS z jednej adresy.
/// </summary>
public static class RateLimitingExtensions
{
    /// <summary>
    /// Politika pre control plane MCP (ADR-0014). Overenie master hesla je **Argon2id** —
    /// zámerne memory-hard (64 MB na jeden výpočet). Endpoint je anonymný (mimo SSO), takže bez
    /// ohraničenia **súbežnosti** by distribuovaný útok (veľa IP × zlé heslo) vyrobil desiatky GB
    /// alokácií a zhodil proces — globálny per-IP limiter proti tomu nepomôže, ten ohraničuje
    /// len rýchlosť jednej adresy. Concurrency limiter stropuje pamäť bez ohľadu na počet zdrojov.
    /// </summary>
    public const string McpControlPolicy = "kyberware-mcp-control";

    /// <summary>Koľko overení master hesla smie bežať naraz (2 × 64 MB ≈ 128 MB strop).</summary>
    private const int McpControlConcurrency = 2;

    /// <summary>
    /// Krátka fronta, aby break-glass zásah operátora nedostal 429 len preto, že útočník
    /// práve drží oba sloty — počká si, útočník nad rámec fronty je odmietnutý bez hashovania.
    /// </summary>
    private const int McpControlQueue = 4;

    /// <summary>
    /// Zaregistruje globálny per-IP rate limiter, ktorý pri prekročení vráti
    /// HTTP <c>429 Too Many Requests</c>, a politiku pre control plane MCP.
    /// </summary>
    /// <param name="services">DI kolekcia.</param>
    /// <param name="permitLimit">Počet povolených requestov na okno (default 100).</param>
    /// <param name="windowSeconds">Dĺžka okna v sekundách (default 10).</param>
    public static IServiceCollection AddKyberwareRateLimiting(
        this IServiceCollection services,
        int permitLimit = 100,
        int windowSeconds = 10)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            // Partícia priamo na IPAddress (equatable) — bez alokácie stringu na každom requeste.
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, IPAddress>(context =>
            {
                var partitionKey = context.Connection.RemoteIpAddress ?? IPAddress.None;

                return RateLimitPartition.GetFixedWindowLimiter(partitionKey, _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = permitLimit,
                    Window = TimeSpan.FromSeconds(windowSeconds),
                    QueueLimit = 0,
                });
            });

            // Jedna spoločná partícia (nie per-IP) — strop platí naprieč všetkými zdrojmi.
            options.AddPolicy(McpControlPolicy, _ =>
                RateLimitPartition.GetConcurrencyLimiter(McpControlPolicy, _ => new ConcurrencyLimiterOptions
                {
                    PermitLimit = McpControlConcurrency,
                    QueueLimit = McpControlQueue,
                    QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                }));
        });

        return services;
    }
}
