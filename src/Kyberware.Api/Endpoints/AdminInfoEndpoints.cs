using Kyberware.Shared.Configuration;
using Microsoft.Extensions.Options;

namespace Kyberware.Api.Endpoints;

/// <summary>
/// Admin endpoint s verziou, buildom a základným runtime info o aplikácii. Odhaľuje commit,
/// prostredie a stav auth → prístup riadi hostiteľ na úrovni skupiny (<c>Program.cs</c>):
/// za loginom keď je auth zapnutá; v Development bez auth anonymne; v produkcii bez auth
/// sa nemapuje. Pre verejnú liveness slúži <c>/api/v1/health</c>.
/// </summary>
public static class AdminInfoEndpoints
{
    public static IEndpointRouteBuilder MapAdminInfoEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/info", (
            IOptions<KyberwareOptions> options,
            IConfiguration configuration,
            IHostEnvironment environment) =>
        {
            var build = BuildInfo.Current;

            return Results.Ok(new ApplicationInfoDto(
                Application: options.Value.Application.Name,
                Environment: environment.EnvironmentName,
                Version: build.Version,
                Commit: build.Commit,
                BuiltUtc: build.BuiltUtc,
                AuthenticationEnabled: configuration.GetValue<bool>("Authentication:Enabled"),
                ServerTimeUtc: DateTimeOffset.UtcNow,
                MinSupportedClientVersion: configuration["Client:MinSupportedVersion"] is { Length: > 0 } min ? min : null));
        })
        .WithTags("admin", "info")
        .WithName("GetApplicationInfo")
        .WithDescription("Vráti verziu, build a základné info o aplikácii. Vyžaduje prihlásenie.");

        return app;
    }
}
