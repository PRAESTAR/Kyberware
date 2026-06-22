using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace Kyberware.Hosting;

/// <summary>
/// Zdieľané bezpečnostné HTTP hlavičky pre všetkých hostiteľov Kyberware
/// (viď ADR-0008). Jedno miesto pravdy — nereplikovať v jednotlivých hostiteľoch.
/// </summary>
public static class SecurityHeadersExtensions
{
    /// <summary>
    /// Pridá statické bezpečnostné hlavičky na každú odpoveď a odstráni hlavičky,
    /// ktoré prezrádzajú technológiu (<c>Server</c>, <c>X-Powered-By</c>).
    /// </summary>
    /// <remarks>
    /// CSP je zámerne prísne (<c>default-src 'none'</c>) — web zatiaľ nezobrazuje UI
    /// (len prázdne 200 + /api JSON). Po zapnutí SPA bude treba CSP uvoľniť.
    /// </remarks>
    public static IApplicationBuilder UseKyberwareSecurityHeaders(this IApplicationBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        return app.Use(async (context, next) =>
        {
            context.Response.OnStarting(static state =>
            {
                var response = (HttpResponse)state;
                var headers = response.Headers;

                headers["X-Content-Type-Options"] = "nosniff";
                headers["X-Frame-Options"] = "DENY";
                headers["Referrer-Policy"] = "no-referrer";
                headers["Content-Security-Policy"] = "default-src 'none'; frame-ancestors 'none'; base-uri 'none'";
                headers["Permissions-Policy"] = "geolocation=(), microphone=(), camera=()";
                headers["X-Permitted-Cross-Domain-Policies"] = "none";

                // Anti-fingerprinting: odstránime hlavičky prezrádzajúce server/stack.
                headers.Remove("Server");
                headers.Remove("X-Powered-By");

                return Task.CompletedTask;
            }, context.Response);

            await next();
        });
    }
}
