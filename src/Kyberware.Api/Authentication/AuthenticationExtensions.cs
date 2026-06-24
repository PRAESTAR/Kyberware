using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Identity.Web;

namespace Kyberware.Api.Authentication;

/// <summary>
/// Conditional registrácia Microsoft Entra (SSO) pre Kyberware.Api.
/// </summary>
public static class AuthenticationExtensions
{
    public static bool AddKyberwareAuthentication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var section = configuration.GetSection(AuthenticationOptions.SectionName);
        var options = section.Get<AuthenticationOptions>() ?? new AuthenticationOptions();

        services.Configure<AuthenticationOptions>(section);

        if (!options.Enabled)
        {
            return false;
        }

        ValidateOptions(options);

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddMicrosoftIdentityWebApi(
                jwtBearerOptions => section.Bind("MicrosoftEntra", jwtBearerOptions),
                identityOptions => section.Bind("MicrosoftEntra", identityOptions));

        services.AddAuthorization(authz =>
        {
            var defaultPolicy = new AuthorizationPolicyBuilder(JwtBearerDefaults.AuthenticationScheme)
                .RequireAuthenticatedUser()
                .Build();

            authz.DefaultPolicy = defaultPolicy;
            authz.FallbackPolicy = defaultPolicy;
        });

        return true;
    }

    public static IApplicationBuilder UseKyberwareAuthentication(this IApplicationBuilder app)
    {
        app.UseAuthentication();
        app.UseAuthorization();
        return app;
    }

    private static void ValidateOptions(AuthenticationOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.MicrosoftEntra.TenantId))
        {
            throw new InvalidOperationException(
                "Authentication:MicrosoftEntra:TenantId je povinné keď Authentication:Enabled = true.");
        }

        if (string.IsNullOrWhiteSpace(options.MicrosoftEntra.ClientId))
        {
            throw new InvalidOperationException(
                "Authentication:MicrosoftEntra:ClientId je povinné keď Authentication:Enabled = true.");
        }
    }
}
