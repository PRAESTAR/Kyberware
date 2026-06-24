# MongoDB

MongoDB je dátové úložisko pre **pološtruktúrované** a **dokumentové dáta** — typicky:

- raw payloady prichádzajúce z externých systémov,
- integračné správy s premenlivou schémou,
- audit log eventov pri vyššom objeme,
- cache odpovedí externých API.

Klient: `MongoDB.Driver` 3.x.

## MongoOptions

```csharp title="Persistence/Mongo/MongoOptions.cs"
public sealed class MongoOptions
{
    public const string SectionName = "Mongo";
    public string ConnectionString { get; init; } = string.Empty;
    public string Database { get; init; } = "Kyberware";
}
```

V `config/kyberware.json` (sekcia `Database:Mongo`):

```json
"Database": {
  "Mongo": {
    "ConnectionString": "mongodb://localhost:27017",
    "Database": "Kyberware"
  }
}
```

## MongoContext

```csharp title="Persistence/Mongo/MongoContext.cs"
public sealed class MongoContext
{
    private readonly IMongoDatabase _database;

    public MongoContext(IOptions<MongoOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var settings = options.Value;
        if (string.IsNullOrWhiteSpace(settings.ConnectionString))
        {
            throw new InvalidOperationException("MongoDB connection string nie je nastavený.");
        }

        var client = new MongoClient(settings.ConnectionString);
        _database = client.GetDatabase(settings.Database);
    }

    public IMongoDatabase Database => _database;

    public IMongoCollection<TDocument> GetCollection<TDocument>(string name) =>
        _database.GetCollection<TDocument>(name);
}
```

Registrovaný ako **singleton** — `MongoClient` je thread-safe a inštanciu zdieľame.

## Vzor: store pre integračné správy

```csharp title="Persistence/Mongo/IntegrationMessageStore.cs (plánované)"
public interface IIntegrationMessageStore
{
    Task SaveAsync(IntegrationMessage message, CancellationToken ct);
    Task<IReadOnlyList<IntegrationMessage>> GetForIntegrationAsync(Guid integrationId, CancellationToken ct);
}

public sealed class IntegrationMessageStore : IIntegrationMessageStore
{
    private readonly IMongoCollection<IntegrationMessage> _collection;

    public IntegrationMessageStore(MongoContext ctx)
    {
        _collection = ctx.GetCollection<IntegrationMessage>("integration_messages");
    }

    public Task SaveAsync(IntegrationMessage message, CancellationToken ct) =>
        _collection.InsertOneAsync(message, cancellationToken: ct);

    public async Task<IReadOnlyList<IntegrationMessage>> GetForIntegrationAsync(
        Guid integrationId, CancellationToken ct)
    {
        var filter = Builders<IntegrationMessage>.Filter.Eq(x => x.IntegrationId, integrationId);
        return await _collection.Find(filter).ToListAsync(ct);
    }
}
```

## Konvencie

1. **Názvy kolekcií** — snake_case (`integration_messages`, `audit_events`).
2. **Dokumenty sú samostatné triedy** v `Persistence/Mongo/Documents/`. Nikdy neukladaj Domain entity priamo (rozdielny životný cyklus).
3. **Indexy** registrujeme cez `EnsureIndex` v jednorázovej init fáze (alebo cez deployment skript).
4. **`Guid` v Mongo** používame s `[BsonGuidRepresentation(GuidRepresentation.Standard)]` — kompatibilné cez programovacie jazyky.

## Indexovanie

```csharp
var indexKeys = Builders<IntegrationMessage>.IndexKeys
    .Ascending(x => x.IntegrationId)
    .Descending(x => x.ReceivedAt);
await _collection.Indexes.CreateOneAsync(new CreateIndexModel<IntegrationMessage>(indexKeys));
```

Indexy v Mongo sú lacnejšie ako v SQL — nepodceňujeme ich.

## Local dev setup

```powershell
# Docker desktop / Podman
docker run --name kyberware-mongo -p 27017:27017 -d mongo:7

# pre admin GUI
docker run --name kyberware-mongo-express -p 8081:8081 `
  -e ME_CONFIG_MONGODB_URL=mongodb://host.docker.internal:27017 `
  -d mongo-express
```

## Tipy

- **Bulk operations** — pre veľké dávky `InsertManyAsync` namiesto opakovaného `InsertOneAsync`.
- **Projekcie** — fetchuj len potrebné polia (`Project<TProjection>`).
- **Nepoužívame transactions naprieč kolekciami** v MVP — Mongo transakcie majú nezanedbateľný overhead a sú scope-nuté na replikaset.
