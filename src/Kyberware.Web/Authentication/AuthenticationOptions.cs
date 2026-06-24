namespace Kyberware.Web.Authentication;

/// <summary>
/// Konfigurácia autentifikácie pre Kyberware.Web hostiteľa.
/// Sekcia "Authentication" v appsettings.json.
/// </summary>
public sealed class AuthenticationOptions
{
    public const string SectionName = "Authentication";

    /// <summary>
    /// Hlavný feature flag — keď false, autentifikácia je úplne vypnutá
    /// a všetky endpointy sú prístupné anonymne.
    /// </summary>
    public bool Enabled { get; init; }

    /// <summary>
    /// Konfigurácia Microsoft Entra ID (Azure AD).
    /// </summary>
    public MicrosoftEntraOptions MicrosoftEntra { get; init; } = new();
}

/// <summary>
/// Sekcia "Authentication:MicrosoftEntra" — Entra app registration pre Kyberware.Web ako
/// interaktívny **OIDC web-app** (login používateľa cez Microsoft, ADR-0010).
/// </summary>
public sealed class MicrosoftEntraOptions
{
    /// <summary>Default authority URL. Pre verejný cloud `https://login.microsoftonline.com/`.</summary>
    public string Instance { get; init; } = "https://login.microsoftonline.com/";

    /// <summary>GUID Entra tenantu.</summary>
    public string TenantId { get; init; } = string.Empty;

    /// <summary>Application (client) ID Entra registrácie pre Kyberware.Web.</summary>
    public string ClientId { get; init; } = string.Empty;

    /// <summary>
    /// Client secret (confidential web app, authorization code flow). **Drž v
    /// `kyberware.Local.json` / ENV — nikdy v gite.**
    /// </summary>
    public string? ClientSecret { get; init; }

    /// <summary>Doména tenantu (napr. `kontoso.onmicrosoft.com`).</summary>
    public string Domain { get; init; } = string.Empty;

    /// <summary>OIDC callback path; redirect URI (`&lt;host&gt;/signin-oidc`) musí byť v Entra registrácii.</summary>
    public string CallbackPath { get; init; } = "/signin-oidc";

    /// <summary>(Voliteľné) Audience — relevantné len pri volaní downstream API.</summary>
    public string? Audience { get; init; }

    /// <summary>(Voliteľné) Default scope pre downstream API. Default `access_as_user`.</summary>
    public string DefaultScope { get; init; } = "access_as_user";
}
