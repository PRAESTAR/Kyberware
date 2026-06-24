using Kyberware.Shared.Configuration;
using Microsoft.Extensions.Options;

namespace Kyberware.Web.Endpoints;

/// <summary>
/// Admin endpoint s verziou, buildom a základným runtime info o aplikácii.
/// Ľahšia alternatíva k plnému dumpu cez <c>/api/admin/configuration</c>.
/// </summary>
public static class AdminInfoEndpoints
{
    public static IEndpointRouteBuilder MapAdminInfoEndpoints(this IEndpointRouteBuilder app)
    {
        // Info je anonymné (ako health) — slúži aj na diagnostiku verzie nasadenia.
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
                ServerTimeUtc: DateTimeOffset.UtcNow));
        })
        .AllowAnonymous()
        .WithTags("admin", "info")
        .WithName("GetApplicationInfo")
        .WithDescription("Vráti verziu, build a základné info o aplikácii.");

        return app;
    }
}
