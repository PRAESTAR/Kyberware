namespace Kyberware.Infrastructure.Persistence.Mongo;

/// <summary>
/// Konfigurácia MongoDB pripojenia (sekcia "Database:Mongo" v kyberware.json).
/// </summary>
public sealed class MongoOptions
{
    public const string SectionName = "Database:Mongo";

    public string ConnectionString { get; init; } = string.Empty;

    public string Database { get; init; } = "Kyberware";
}
