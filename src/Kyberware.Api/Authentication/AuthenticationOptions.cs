namespace Kyberware.Api.Authentication;

/// <summary>
/// Konfigurácia autentifikácie pre Kyberware.Api (verejné integračné API).
/// Sekcia "Authentication" v appsettings.json.
/// </summary>
public sealed class AuthenticationOptions
{
    public const string SectionName = "Authentication";

    /// <summary>
    /// Hlavný feature flag — keď false, autentifikácia je vypnutá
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
/// pre Api ako resource server.
/// </summary>
public sealed class MicrosoftEntraOptions
{
    public string Instance { get; init; } = "https://login.microsoftonline.com/";

    public string TenantId { get; init; } = string.Empty;

    public string ClientId { get; init; } = string.Empty;

    public string Domain { get; init; } = string.Empty;

    public string? Audience { get; init; }

    public string DefaultScope { get; init; } = "access_as_user";
}
