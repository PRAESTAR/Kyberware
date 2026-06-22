# Dáta — prehľad

Kyberware používa **dva typy úložísk**, každý pre iný profil dát:

| Úložisko | Pre čo | Knižnica |
| --- | --- | --- |
| **MS SQL Server** | štruktúrované, transakčné dáta s vzťahmi | EF Core 10 |
| **MongoDB** | pološtruktúrované dokumenty, payloady, raw eventy | MongoDB.Driver 3 |

Rozhodnutie zachytené v [ADR-0004](../architecture/decisions/0004-mssql-mongo-dual.md).

## Spoločná Infrastructure registrácia

```csharp title="src/Kyberware.Infrastructure/DependencyInjection.cs"
public static IServiceCollection AddKyberwareInfrastructure(
    this IServiceCollection services,
    IConfiguration configuration)
{
    // MS SQL cez EF Core (centrálny config: Database:SqlServer:ConnectionString)
    var sqlConnection = configuration["Database:SqlServer:ConnectionString"]
        ?? throw new InvalidOperationException("Database:SqlServer:ConnectionString nie je nastavený.");
    services.AddDbContext<KyberwareDbContext>(options =>
        options.UseSqlServer(sqlConnection, sql => sql.EnableRetryOnFailure(maxRetryCount: 5)));

    // MongoDB
    services.Configure<MongoOptions>(configuration.GetSection(MongoOptions.SectionName));
    services.AddSingleton<MongoContext>();

    services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();
    services.AddHttpClient();

    return services;
}
```

## Pravidlá

1. **Application vrstva nepozná konkrétne úložisko** — vidí len `IRepository<T>` (SQL) alebo špecifické interfaces pre Mongo (`IIntegrationMessageStore`, ...).
2. **Repozitárové implementácie** žijú v `Infrastructure/Persistence/Sql/Repositories/` resp. `Infrastructure/Persistence/Mongo/...`.
3. **Cross-store transakcie** riešime cez **outbox pattern** (zatiaľ neimplementované).
4. **Migrácie** EF Core riadime cez `dotnet ef` z hostiteľa, ktorý referencuje Infrastructure.

## Ďalej

- [MS SQL](ms-sql.md) — DbContext, migrácie, repozitáre.
- [MongoDB](mongodb.md) — kontext, kolekcie, indexy.
