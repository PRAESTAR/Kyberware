namespace Kyberware.Client.Offline;

/// <summary>
/// Výsledok čítania cez cache-aside — buď čerstvé dáta zo servera, alebo posledný známy stav
/// z lokálnej cache (offline banner „Offline — dáta z [čas]", ADR-0019 bod 5).
/// </summary>
public sealed record OfflineAwareResult<T>(T? Value, bool IsFromCache, DateTimeOffset? CachedAtUtc)
{
    public static OfflineAwareResult<T> Live(T value) => new(value, IsFromCache: false, CachedAtUtc: null);

    public static OfflineAwareResult<T> FromCache(T value, DateTimeOffset cachedAtUtc) =>
        new(value, IsFromCache: true, CachedAtUtc: cachedAtUtc);

    /// <summary>Žiadne živé dáta ani cache — prvé spustenie bez pripojenia.</summary>
    public static OfflineAwareResult<T> Empty { get; } = new(default, IsFromCache: true, CachedAtUtc: null);
}
