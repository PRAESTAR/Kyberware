using Kyberware.Client.Offline;
using LiteDB;
using JsonSerializer = System.Text.Json.JsonSerializer;

namespace Kyberware.Desktop.Offline;

/// <summary>
/// LiteDB (pure-managed, embedded) s AES šifrovaním celého súboru cez heslo z DPAPI-chráneného
/// kľúča (ADR-0019 bod 5). Hodnoty sa serializujú ako JSON — jedna kolekcia, kľúč = <c>key</c>.
/// </summary>
public sealed class LiteDbOfflineCache : IOfflineCache, IDisposable
{
    private const string CollectionName = "cache";

    private readonly LiteDatabase _database;

    public LiteDbOfflineCache(string databaseFilePath, string password)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(databaseFilePath);
        ArgumentException.ThrowIfNullOrWhiteSpace(password);

        var directory = Path.GetDirectoryName(databaseFilePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var connection = new ConnectionString { Filename = databaseFilePath, Password = password };
        try
        {
            _database = new LiteDatabase(connection);
        }
        catch (LiteException)
        {
            // Súbor sa nedá otvoriť — poškodený, alebo zašifrovaný starým kľúčom (DPAPI kľúč sa
            // medzitým regeneroval, viď DpapiKeyProtector). Cache sú odvodené dáta bez zdroja
            // pravdy, takže ju bezpečne zahodíme a založíme nanovo; cenou je jedno online načítanie.
            File.Delete(databaseFilePath);
            _database = new LiteDatabase(connection);
        }
    }

    public Task<CachedValue<T>?> TryGetAsync<T>(string key, CancellationToken cancellationToken) =>
        Task.Run(
            () =>
            {
                var collection = _database.GetCollection<CacheDocument>(CollectionName);
                var document = collection.FindById(key);
                if (document is null)
                {
                    return (CachedValue<T>?)null;
                }

                var value = JsonSerializer.Deserialize<T>(document.JsonValue);
                return value is null
                    ? null
                    : new CachedValue<T>(value, new DateTimeOffset(document.RetrievedAtUtc, TimeSpan.Zero));
            },
            cancellationToken);

    public Task SetAsync<T>(string key, T value, CancellationToken cancellationToken) =>
        Task.Run(
            () =>
            {
                var collection = _database.GetCollection<CacheDocument>(CollectionName);
                collection.Upsert(new CacheDocument
                {
                    Id = key,
                    JsonValue = JsonSerializer.Serialize(value),
                    RetrievedAtUtc = DateTime.UtcNow,
                });
            },
            cancellationToken);

    public Task PurgeAllAsync(CancellationToken cancellationToken) =>
        Task.Run(
            () => _database.GetCollection<CacheDocument>(CollectionName).DeleteAll(),
            cancellationToken);

    public void Dispose() => _database.Dispose();

    private sealed class CacheDocument
    {
        [BsonId]
        public string Id { get; set; } = string.Empty;

        public string JsonValue { get; set; } = string.Empty;

        public DateTime RetrievedAtUtc { get; set; }
    }
}
