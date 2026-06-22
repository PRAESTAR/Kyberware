namespace Kyberware.Web.Client.Authentication;

/// <summary>
/// Konfiguračný kontrakt sekcie "Authentication" v wwwroot/appsettings.json.
/// </summary>
public sealed class AuthenticationOptions
{
    public const string SectionName = "Authentication";

    public bool Enabled { get; init; }

    public MicrosoftEntraOptions MicrosoftEntra { get; init; } = new();
}

public sealed class MicrosoftEntraOptions
{
    /// <summary>Authority URL: typicky `https://login.microsoftonline.com/&lt;tenantId&gt;`.</summary>
    public string Authority { get; init; } = string.Empty;

    /// <summary>Application (client) ID Entra registrácie pre WASM SPA.</summary>
    public string ClientId { get; init; } = string.Empty;

    /// <summary>Default redirect URI po prihlásení (relatívne k base URL aplikácie).</summary>
    public string RedirectUri { get; init; } = "/authentication/login-callback";

    /// <summary>Default redirect URI po odhlásení.</summary>
    public string PostLogoutRedirectUri { get; init; } = "/authentication/logout-callback";

    /// <summary>Scopes ktoré SPA žiada od resource API (typicky `api://&lt;apiClientId&gt;/access_as_user`).</summary>
    public IReadOnlyList<string> Scopes { get; init; } = Array.Empty<string>();
}
