namespace Kyberware.Client.Auth;

/// <summary>
/// Získava Bearer token pre volania voči <c>Kyberware.Api</c>. Konkrétnu implementáciu
/// (MSAL.NET, public client + PKCE) poskytuje hostiteľský natívny klient (ADR-0019 bod 2).
/// </summary>
public interface IAccessTokenProvider
{
    /// <summary>
    /// Vráti platný access token pre prihláseného používateľa, alebo <c>null</c>, ak nikto
    /// nie je prihlásený (request potom pokračuje anonymne — funguje pre verejné endpointy).
    /// </summary>
    Task<string?> GetAccessTokenAsync(CancellationToken cancellationToken);
}
