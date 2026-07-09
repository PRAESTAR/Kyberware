namespace Kyberware.Client.Offline;

/// <summary>
/// Lokálna šifrovaná cache pre offline-read-only režim (ADR-0019 bod 5) — cache-aside per pohľad.
/// Konkrétnu implementáciu (LiteDB + OS DPAPI šifrovanie) poskytuje natívny hostiteľ.
/// </summary>
public interface IOfflineCache
{
    /// <summary>Vráti poslednú uloženú hodnotu pre daný kľúč, alebo <c>null</c>, ak nič nie je uložené.</summary>
    Task<CachedValue<T>?> TryGetAsync<T>(string key, CancellationToken cancellationToken);

    /// <summary>Uloží/prepíše hodnotu pre daný kľúč (posledný úspešne stiahnutý stav).</summary>
    Task SetAsync<T>(string key, T value, CancellationToken cancellationToken);

    /// <summary>Vymaže celú cache — volá sa pri odhlásení / deaktivácii používateľa (GDPR, ADR-0011/ADR-0018).</summary>
    Task PurgeAllAsync(CancellationToken cancellationToken);
}

/// <summary>Uložená hodnota s časom, kedy bola naposledy úspešne stiahnutá zo servera.</summary>
public sealed record CachedValue<T>(T Value, DateTimeOffset RetrievedAtUtc);
