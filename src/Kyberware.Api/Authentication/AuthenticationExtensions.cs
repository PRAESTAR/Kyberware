using System.Security.Claims;
using Kyberware.Application.Abstractions;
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

        // JIT provisioning (ADR-0018): po validácii JWT tokenu sa lokálny používateľ založí /
        // aktualizuje podľa stabilného Entra object id. Deaktivované konto prístup nedostane.
        services.Configure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, jwtBearer =>
        {
            jwtBearer.Events ??= new JwtBearerEvents();
            var previousHandler = jwtBearer.Events.OnTokenValidated;
            jwtBearer.Events.OnTokenValidated = async context =>
            {
                if (previousHandler is not null)
                {
                    await previousHandler(context);
                }

                await ProvisionUserAsync(context);
            };
        });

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

    /// <summary>
    /// JIT provisioning po validácii tokenu (ADR-0018): identita kotvená na <c>oid</c>, Entra je
    /// zdroj pravdy pre e-mail/meno, deaktivované konto prístup nedostane. Beží pri každom requeste
    /// s tokenom — DB šetrí <c>CachedUserProvisioningService</c> (registrácia v Infrastructure).
    /// </summary>
    private static async Task ProvisionUserAsync(TokenValidatedContext context)
    {
        var principal = context.Principal;
        var objectId = principal?.GetObjectId();
        if (principal is null || !Guid.TryParse(objectId, out var entraObjectId))
        {
            context.Fail("Token neobsahuje platný object id (oid claim).");
            return;
        }

        var email = principal.GetLoginHint()
            ?? principal.FindFirstValue("preferred_username")
            ?? principal.FindFirstValue(ClaimTypes.Email)
            ?? string.Empty;
        var displayName = principal.GetDisplayName() ?? email;

        var provisioning = context.HttpContext.RequestServices
            .GetRequiredService<IUserProvisioningService>();
        var result = await provisioning.UpsertOnLoginAsync(
            entraObjectId, email, displayName, context.HttpContext.RequestAborted);

        if (!result.IsActive)
        {
            // Žiadne PII v hláške ani v logu — len interné Id (loguje provisioning služba).
            context.Fail("Konto je deaktivované.");
        }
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
