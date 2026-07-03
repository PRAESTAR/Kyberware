using Kyberware.Shared.Configuration;

namespace Kyberware.Web.Endpoints;

/// <summary>
/// Diagnostické endpointy hostiteľa Kyberware.Web.
/// </summary>
public static class AdminHealthEndpoints
{
    public static IEndpointRouteBuilder MapAdminHealthEndpoints(this IEndpointRouteBuilder app)
    {
        // Health je vždy anonymný (warmup / liveness probe), aj keď je zapnuté Entra SSO.
        // Verzia je čisté SemVer z BuildInfo (build-info.json) — assembly verzia je 4-miestna
        // a stráca pred-vydaniové suffixy (-rc.1 a pod.).
        app.MapGet("/health", (IHostEnvironment env) => Results.Ok(new
        {
            status = "ok",
            service = "Kyberware.Web",
            environment = env.EnvironmentName,
            version = BuildInfo.Current.Version,
            utcNow = DateTimeOffset.UtcNow,
        }))
        .AllowAnonymous()
        .WithTags("admin", "health")
        .WithName("GetAdminHealth");

        return app;
    }
}
