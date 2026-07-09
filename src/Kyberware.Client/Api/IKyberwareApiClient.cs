using Kyberware.Shared.Configuration;

namespace Kyberware.Client.Api;

/// <summary>
/// Typovaný klient pre <c>Kyberware.Api</c> — jediný vstupný bod pre natívneho klienta (ADR-0019).
/// </summary>
public interface IKyberwareApiClient
{
    /// <summary>Zavolá <c>GET /api/v1/health</c> (anonymné). Vráti <c>true</c>, ak API odpovedalo 200.</summary>
    Task<bool> CheckHealthAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Zavolá <c>GET /api/v1/admin/info</c> (vyžaduje prihlásenie, keď je auth zapnutá).
    /// Vráti <c>null</c>, ak endpoint nie je dostupný (napr. 401/404 v produkcii bez auth).
    /// </summary>
    Task<ApplicationInfoDto?> GetApplicationInfoAsync(CancellationToken cancellationToken);
}
