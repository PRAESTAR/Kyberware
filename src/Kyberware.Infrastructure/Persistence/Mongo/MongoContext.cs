using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace Kyberware.Infrastructure.Persistence.Mongo;

/// <summary>
/// Wrapper nad <see cref="IMongoDatabase"/> registrovaný ako singleton v DI.
/// </summary>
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
