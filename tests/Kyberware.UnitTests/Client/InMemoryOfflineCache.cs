using Kyberware.Client.Offline;

namespace Kyberware.UnitTests.Client;

/// <summary>In-memory <see cref="IOfflineCache"/> pre testy — bez LiteDB/DPAPI závislostí.</summary>
internal sealed class InMemoryOfflineCache : IOfflineCache
{
    private readonly Dictionary<string, object> _store = [];

    public Task<CachedValue<T>?> TryGetAsync<T>(string key, CancellationToken cancellationToken) =>
        Task.FromResult(_store.TryGetValue(key, out var value) ? (CachedValue<T>?)value : null);

    public Task SetAsync<T>(string key, T value, CancellationToken cancellationToken)
    {
        _store[key] = new CachedValue<T>(value, DateTimeOffset.UtcNow);
        return Task.CompletedTask;
    }

    public Task PurgeAllAsync(CancellationToken cancellationToken)
    {
        _store.Clear();
        return Task.CompletedTask;
    }
}
