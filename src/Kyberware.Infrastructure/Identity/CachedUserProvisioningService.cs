using Kyberware.Application.Abstractions;
using Microsoft.Extensions.Caching.Memory;

namespace Kyberware.Infrastructure.Identity;

/// <summary>
/// Krátkodobá cache nad JIT provisioningom (ADR-0018). Pri JWT Bearer modeli (ADR-0019) beží
/// <c>OnTokenValidated</c> pri **každom** requeste s tokenom — bez cache by každé API volanie
/// robilo SELECT + UPDATE (write-amplifikácia proti cieľu 1M používateľov, ADR-0008). Cache drží
/// výsledok per Entra object id na <see cref="CacheTtl"/>; DB sa dotkne najviac raz za okno.
/// </summary>
/// <remarks>
/// Bezpečnostné okno: deaktivácia používateľa sa prejaví najneskôr po <see cref="CacheTtl"/> —
/// výrazne kratšie než životnosť Entra access tokenu (~60–90 min), ktorá je aj tak spodná hranica
/// pre odobratie prístupu. Neaktívne výsledky sa **necachujú** (každý pokus deaktivovaného konta
/// ide do DB a je odmietnutý). Zmena e-mailu/mena v Entre obchádza cache (Entra je zdroj pravdy).
/// </remarks>
public sealed class CachedUserProvisioningService : IUserProvisioningService
{
    /// <summary>Okno, počas ktorého sa provisioning pre daný <c>oid</c> neopakuje.</summary>
    public static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(5);

    private readonly IUserProvisioningService _inner;
    private readonly IMemoryCache _cache;

    public CachedUserProvisioningService(IUserProvisioningService inner, IMemoryCache cache)
    {
        ArgumentNullException.ThrowIfNull(inner);
        ArgumentNullException.ThrowIfNull(cache);
        _inner = inner;
        _cache = cache;
    }

    public async Task<UserProvisioningResult> UpsertOnLoginAsync(
        Guid entraObjectId,
        string email,
        string displayName,
        CancellationToken cancellationToken = default)
    {
        var cacheKey = $"jit-provisioning:{entraObjectId:N}";

        if (_cache.TryGetValue(cacheKey, out CachedEntry? entry) && entry is not null
            && string.Equals(entry.Email, email, StringComparison.Ordinal)
            && string.Equals(entry.DisplayName, displayName, StringComparison.Ordinal))
        {
            return entry.Result;
        }

        var result = await _inner.UpsertOnLoginAsync(entraObjectId, email, displayName, cancellationToken)
            .ConfigureAwait(false);

        if (result.IsActive)
        {
            _cache.Set(cacheKey, new CachedEntry(email, displayName, result), CacheTtl);
        }
        else
        {
            // Deaktivované konto sa necachuje — a prípadný starší aktívny zápis zahodíme,
            // aby deaktivácia platila okamžite pri ďalšom requeste.
            _cache.Remove(cacheKey);
        }

        return result;
    }

    private sealed record CachedEntry(string Email, string DisplayName, UserProvisioningResult Result);
}
