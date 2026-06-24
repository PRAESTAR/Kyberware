namespace Kyberware.Web.Endpoints;

/// <summary>
/// Diagnostické endpointy hostiteľa Kyberware.Web.
/// </summary>
public static class AdminHealthEndpoints
{
    public static IEndpointRouteBuilder MapAdminHealthEndpoints(this IEndpointRouteBuilder app)
    {
        // Health je vždy anonymný (warmup / liveness probe), aj keď je zapnuté Entra SSO.
        app.MapGet("/health", (IHostEnvironment env) => Results.Ok(new
        {
            status = "ok",
            service = "Kyberware.Web",
            environment = env.EnvironmentName,
            version = typeof(AdminHealthEndpoints).Assembly.GetName().Version?.ToString() ?? "0.0.0",
            utcNow = DateTimeOffset.UtcNow,
        }))
        .AllowAnonymous()
        .WithTags("admin", "health")
        .WithName("GetAdminHealth");

        return app;
    }
}
