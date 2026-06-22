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
/// Sekcia "Authentication:MicrosoftEntra" — konfigurácia Entra app registration
/// pre Web ako resource API (validuje tokeny vydané pre SPA klienta).
/// </summary>
public sealed class MicrosoftEntraOptions
{
    /// <summary>Default authority URL. Pre verejný cloud `https://login.microsoftonline.com/`.</summary>
    public string Instance { get; init; } = "https://login.microsoftonline.com/";

    /// <summary>GUID Entra tenantu.</summary>
    public string TenantId { get; init; } = string.Empty;

    /// <summary>Application (client) ID Entra registrácie pre Kyberware.Web ako Web API.</summary>
    public string ClientId { get; init; } = string.Empty;

    /// <summary>Doména tenantu (napr. `kontoso.onmicrosoft.com`).</summary>
    public string Domain { get; init; } = string.Empty;

    /// <summary>Audience hodnota očakávaná v access tokene (typicky `api://&lt;clientId&gt;`).</summary>
    public string? Audience { get; init; }

    /// <summary>Scope (delegated permission) ktorý SPA klient žiada od tohto API. Default `access_as_user`.</summary>
    public string DefaultScope { get; init; } = "access_as_user";
}
