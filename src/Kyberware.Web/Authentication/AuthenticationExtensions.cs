using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Identity.Web;

namespace Kyberware.Web.Authentication;

/// <summary>
/// Conditional registrácia Microsoft Entra (SSO) — keď je
/// <c>Authentication:Enabled = false</c>, registrácia sa preskočí
/// a hostiteľ beží anonymne.
/// </summary>
public static class AuthenticationExtensions
{
    /// <summary>
    /// Zaregistruje Entra autentifikáciu ak je v configu povolená.
    /// Vráti <c>true</c> keď je auth aktívna — volajúci musí v takom
    /// prípade zavolať <see cref="UseKyberwareAuthentication"/> v middleware pipeline.
    /// </summary>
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

        // Web API mód — validujeme JWT tokeny vydané Entrou pre SPA klienta.
        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddMicrosoftIdentityWebApi(
                jwtBearerOptions => section.Bind("MicrosoftEntra", jwtBearerOptions),
                identityOptions => section.Bind("MicrosoftEntra", identityOptions));

        services.AddAuthorization(authz =>
        {
            // Default + Fallback policy = každý endpoint vyžaduje prihláseného používateľa,
            // pokiaľ explicitne nie je označený [AllowAnonymous].
            var defaultPolicy = new AuthorizationPolicyBuilder(JwtBearerDefaults.AuthenticationScheme)
                .RequireAuthenticatedUser()
                .Build();

            authz.DefaultPolicy = defaultPolicy;
            authz.FallbackPolicy = defaultPolicy;
        });

        return true;
    }

    /// <summary>
    /// Vloží auth middleware do pipeline. Voľať iba ak
    /// <see cref="AddKyberwareAuthentication"/> vrátilo <c>true</c>.
    /// </summary>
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
