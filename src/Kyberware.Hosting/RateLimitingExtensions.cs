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
    /// Zaregistruje globálny per-IP rate limiter, ktorý pri prekročení vráti
    /// HTTP <c>429 Too Many Requests</c>.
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
        });

        return services;
    }
}
