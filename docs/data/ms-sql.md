# MS SQL Server

EF Core 10 nad MS SQL Serverom je hlavná **transakčná** dátová vrstva.

## DbContext

```csharp title="src/Kyberware.Infrastructure/Persistence/Sql/KyberwareDbContext.cs"
public class KyberwareDbContext : DbContext
{
    public KyberwareDbContext(DbContextOptions<KyberwareDbContext> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Aplikuje všetky IEntityTypeConfiguration<T> z assembly Infrastructure.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(KyberwareDbContext).Assembly);
    }
}
```

## Konfigurácia entít — fluent API v separátnych triedach

Každá entita má vlastnú `IEntityTypeConfiguration<T>` v `Persistence/Sql/Configurations/`. Tým **nemusíme znečistiť Domain EF atribútmi**.

```csharp title="Configurations/IntegrationConfiguration.cs (vzor)"
public sealed class IntegrationConfiguration : IEntityTypeConfiguration<Integration>
{
    public void Configure(EntityTypeBuilder<Integration> builder)
    {
        builder.ToTable("Integrations");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).IsRequired().HasMaxLength(200);
        builder.Property(x => x.EndpointUrl).IsRequired().HasMaxLength(2048);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(32);
        builder.HasIndex(x => x.Name).IsUnique();
    }
}
```

## Connection string

V `appsettings.json`:

```json
"ConnectionStrings": {
  "SqlServer": "Server=.;Database=Kyberware;Trusted_Connection=True;TrustServerCertificate=True;Encrypt=True"
}
```

Pre lokálny dev:

- `Server=.` — local default instance.
- `Trusted_Connection=True` — Windows auth (vhodné pre vývoj a Windows Server s Managed Service Account).
- `Encrypt=True` + `TrustServerCertificate=True` — vyžaduje SQL Server 2022+ alebo aktualizovanú TDS knižnicu.

V produkcii citlivé hodnoty cez **dotnet user-secrets** alebo **appsettings.Local.json** (gitignored).

## Migrácie

Migrácie generujeme z hostiteľa (Web alebo Api), ktorý referencuje Infrastructure:

```powershell
# inicializácia (jednorazovo)
dotnet ef migrations add Initial --project src/Kyberware.Infrastructure --startup-project src/Kyberware.Web

# nová migrácia
dotnet ef migrations add AddIntegrations --project src/Kyberware.Infrastructure --startup-project src/Kyberware.Web

# aplikovanie do DB
dotnet ef database update --project src/Kyberware.Infrastructure --startup-project src/Kyberware.Web
```

Migrácie končia v `src/Kyberware.Infrastructure/Migrations/`.

## Retry policy

`UseSqlServer` má povolený **retry on failure** (5 pokusov). To pokryje krátkodobé výpadky siete a typické transient errory.

```csharp
options.UseSqlServer(sqlConnection, sql => sql.EnableRetryOnFailure(maxRetryCount: 5));
```

## Repozitáre

Konkrétne implementácie `IRepository<T>` budú v `Persistence/Sql/Repositories/` ako vznikajú agregáty. Generická base implementácia (zatiaľ neimplementovaná):

```csharp title="Plánovaný EfRepository<T>"
public class EfRepository<T> : IRepository<T> where T : Entity, IAggregateRoot
{
    private readonly KyberwareDbContext _db;
    public EfRepository(KyberwareDbContext db) => _db = db;

    public Task<T?> GetByIdAsync(Guid id, CancellationToken ct) =>
        _db.Set<T>().FirstOrDefaultAsync(x => x.Id == id, ct);

    public Task AddAsync(T entity, CancellationToken ct) => _db.Set<T>().AddAsync(entity, ct).AsTask();

    public Task UpdateAsync(T entity, CancellationToken ct)
    {
        _db.Set<T>().Update(entity);
        return Task.CompletedTask;
    }

    public Task RemoveAsync(T entity, CancellationToken ct)
    {
        _db.Set<T>().Remove(entity);
        return Task.CompletedTask;
    }
}
```

`SaveChangesAsync` voláme v **Unit of Work** úrovni — buď v middleware, alebo v Application handlerovi.

## Tipy

- **Žiadne lazy loading** — vypnuté default. Používame explicit `Include`.
- **No-tracking pre čítania** — `AsNoTracking()` v Query handleroch.
- **Sériové migrácie cez release pipeline** — nikdy `EnsureCreated` v produkcii.
