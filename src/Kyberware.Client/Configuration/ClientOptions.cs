namespace Kyberware.Client.Configuration;

/// <summary>
/// Lokálna konfigurácia natívneho klienta — nie <c>kyberware.json</c> (ten je serverový),
/// pozri Vývoj → Microsoft Entra SSO.
/// </summary>
/// <param name="ApiBaseUrl">Base URL <c>Kyberware.Api</c> (on-prem adresa zákazníckeho servera).</param>
/// <param name="Authentication">Konfigurácia public client + PKCE prihlásenia.</param>
/// <param name="UpdateFeedUrl">
/// Velopack update feed (ADR-0020) — URL/UNC na interný IIS priečinok s vydaniami klienta.
/// Prázdne/<c>null</c> = auto-update vypnutý (napr. testovacia inštalácia). Voliteľné pole —
/// staršie <c>clientsettings.json</c> bez neho sa načítajú bez zmeny.
/// </param>
public sealed record ClientOptions(
    string ApiBaseUrl,
    ClientAuthenticationOptions Authentication,
    string? UpdateFeedUrl = null)
{
    /// <summary>Prázdna konfigurácia (placeholder pred prvým nastavením wizardom).</summary>
    public static ClientOptions Empty { get; } = new(
        ApiBaseUrl: string.Empty,
        Authentication: new ClientAuthenticationOptions(string.Empty, string.Empty, []));

    /// <summary>Či inštalačný wizard už nastavil API adresu aj prihlásenie (ADR-0019 bod 3).</summary>
    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(ApiBaseUrl) &&
        !string.IsNullOrWhiteSpace(Authentication.ClientId) &&
        !string.IsNullOrWhiteSpace(Authentication.Authority);
}

/// <summary>
/// Entra public client nastavenia (ADR-0019 bod 2, rovnaký model ako mobil, ADR-0016).
/// </summary>
/// <param name="Authority">Napr. <c>https://login.microsoftonline.com/&lt;tenantId&gt;</c>.</param>
/// <param name="ClientId">Application (client) ID registrácie <c>Kyberware.Client</c> (public client).</param>
/// <param name="Scopes">Požadované delegated scopes, napr. <c>api://kyberware-api/access_as_user</c>.</param>
public sealed record ClientAuthenticationOptions(string Authority, string ClientId, IReadOnlyList<string> Scopes);
