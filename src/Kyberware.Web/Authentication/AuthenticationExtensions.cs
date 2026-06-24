using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Identity.Web;

namespace Kyberware.Web.Authentication;

/// <summary>
/// Podmienečná registrácia Microsoft Entra SSO pre Kyberware.Web ako **interaktívny
/// web-app login** (OpenID Connect + cookie — ADR-0010). Keď je
/// <c>Authentication:Enabled = false</c>, registrácia sa preskočí a hostiteľ beží anonymne
/// (pre-alpha „blank" web). Keď je <c>true</c>, neprihlásený používateľ je presmerovaný na
/// Microsoft prihlasovaciu stránku a po prihlásení sa vráti na pôvodnú cestu.
/// </summary>
public static class AuthenticationExtensions
{
    /// <summary>
    /// Zaregistruje OIDC web-app login ak je v configu povolený. Vráti <c>true</c> keď je auth
    /// aktívna — volajúci musí potom zavolať <see cref="UseKyberwareAuthentication"/> v pipeline.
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

        // Interaktívny web-app login: OIDC authorization code flow + cookie session.
        // Neprihlásený používateľ → challenge → redirect na Microsoft Entra.
        services
            .AddAuthentication(OpenIdConnectDefaults.AuthenticationScheme)
            .AddMicrosoftIdentityWebApp(section.GetSection(nameof(AuthenticationOptions.MicrosoftEntra)));

        services.AddAuthorization(authz =>
        {
            // „Všetci môžu všetko" — žiadne roly, len vyžadovaný prihlásený používateľ.
            // FallbackPolicy = aj endpointy bez [Authorize] vyžadujú login (okrem [AllowAnonymous],
            // napr. health). Tým je root / blank stránka za loginom.
            var requireAuthenticated = new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .Build();

            authz.DefaultPolicy = requireAuthenticated;
            authz.FallbackPolicy = requireAuthenticated;
        });

        return true;
    }

    /// <summary>
    /// Vloží auth middleware do pipeline. Volať iba ak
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
        var entra = options.MicrosoftEntra;

        if (string.IsNullOrWhiteSpace(entra.TenantId))
        {
            throw new InvalidOperationException(
                "Authentication:MicrosoftEntra:TenantId je povinné keď Authentication:Enabled = true.");
        }

        if (string.IsNullOrWhiteSpace(entra.ClientId))
        {
            throw new InvalidOperationException(
                "Authentication:MicrosoftEntra:ClientId je povinné keď Authentication:Enabled = true.");
        }

        if (string.IsNullOrWhiteSpace(entra.ClientSecret))
        {
            throw new InvalidOperationException(
                "Authentication:MicrosoftEntra:ClientSecret je povinné keď Authentication:Enabled = true " +
                "(daj ho do kyberware.Local.json alebo ENV — nikdy do gitu).");
        }
    }
}
