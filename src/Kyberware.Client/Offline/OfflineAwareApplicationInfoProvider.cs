using Kyberware.Client.Api;
using Kyberware.Shared.Configuration;

namespace Kyberware.Client.Offline;

/// <summary>
/// Cache-aside pre <c>GET /api/v1/admin/info</c> (ADR-0019 bod 5) — skúsi živé dáta, pri zlyhaní
/// spojenia padne na poslednú cachovanú hodnotu. Žiadne zápisy offline (len čítanie).
/// </summary>
public sealed class OfflineAwareApplicationInfoProvider
{
    private const string CacheKey = "admin-info";

    private readonly IKyberwareApiClient _apiClient;
    private readonly IOfflineCache _cache;

    public OfflineAwareApplicationInfoProvider(IKyberwareApiClient apiClient, IOfflineCache cache)
    {
        ArgumentNullException.ThrowIfNull(apiClient);
        ArgumentNullException.ThrowIfNull(cache);
        _apiClient = apiClient;
        _cache = cache;
    }

    public async Task<OfflineAwareResult<ApplicationInfoDto>> GetAsync(CancellationToken cancellationToken)
    {
        try
        {
            var live = await _apiClient.GetApplicationInfoAsync(cancellationToken).ConfigureAwait(false);
            if (live is not null)
            {
                await _cache.SetAsync(CacheKey, live, cancellationToken).ConfigureAwait(false);
                return OfflineAwareResult<ApplicationInfoDto>.Live(live);
            }
        }
        catch (HttpRequestException)
        {
            // Server nedostupný — padáme na cache nižšie.
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // Timeout (nie explicitné zrušenie volajúcim) — padáme na cache nižšie.
        }

        var cached = await _cache.TryGetAsync<ApplicationInfoDto>(CacheKey, cancellationToken).ConfigureAwait(false);
        return cached is not null
            ? OfflineAwareResult<ApplicationInfoDto>.FromCache(cached.Value, cached.RetrievedAtUtc)
            : OfflineAwareResult<ApplicationInfoDto>.Empty;
    }
}
