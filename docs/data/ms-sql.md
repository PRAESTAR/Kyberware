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

## Úvodná schéma (init databázy)

Prvotná inštalácia vytvorí migrácia **`InitialSchema`** (`dotnet ef database update`). Schéma drží
**verziu systému**, DB-driven nastavenia a základ multi-jazyčnosti. Seed je **1:1** s defaultmi z
`kyberware.json` (názov `Kyberware`, default jazyk `sk`, GA4 vypnuté).

| Tabuľka | Účel | Seed |
| --- | --- | --- |
| `SystemInfo` | **verzia systému** + schémy (singleton, `Id = 1`) | `AppVersion = 1.0.0`, `SchemaVersion = 1` |
| `Settings` | **DB-driven** konfigurácia (key/value) | `Application:Name=Kyberware`, `Localization:DefaultLanguage=sk`, `Analytics:Ga4:Enabled=false`, `Analytics:Ga4:MeasurementId=` |
| `Languages` | podporované jazyky (PK = BCP-47 kód) | `sk` (default), `en` |
| `LocalizedTexts` | generické preklady UI textov | `App.Title` → `sk`/`en` |
| `Users` | používatelia (**PII** — GDPR, ADR-0018); JIT provisioning pri SSO logine | bez seedu |

- **Verzia systému** žije v `SystemInfo` (čitateľná aplikáciou), nezávisle od interného
  `__EFMigrationsHistory`.
- **GA kód** je v `Settings` (`Analytics:Ga4:*`) **aj** v JSON configu — DB je riadiaca, JSON
  seed/fallback (ADR-0012). Pri inicializácii sú 1:1.
- Práve jeden default jazyk vynucuje **filtrovaný unikátny index** (`[IsDefault] = 1`).

### Multi-jazyčnosť — hybrid

- **UI stringy / systémové texty** → generická `LocalizedText` (`ResourceKey` × `LanguageCode`,
  unikátne). Použiteľné hneď.
- **Obsahové entity** (článok, produkt…) → vzor **entita + `*Translation`**
  (napr. `ArticleTranslation(ArticleId, LanguageCode, Title, Body)`, PK `(ArticleId, LanguageCode)`,
  FK na `Languages`) — silnejšia integrita a typovosť. Pridáva sa s prvou obsahovou entitou.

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

`dotnet ef` je **lokálny tool** (`dotnet-tools.json`) a Infrastructure má **design-time factory**
(`KyberwareDbContextFactory`), takže migrácie sa generujú priamo nad Infrastructure (netreba bootovať
hostiteľa). Úvodná migrácia **`InitialSchema`** už existuje.

```powershell
# obnova nastrojov (po klone)
dotnet tool restore

# nova migracia
dotnet ef migrations add AddIntegrations --project src/Kyberware.Infrastructure --output-dir Persistence/Sql/Migrations

# aplikovanie do DB (prvotna instalacia / update)
dotnet ef database update --project src/Kyberware.Infrastructure
```

Migrácie končia v `src/Kyberware.Infrastructure/Persistence/Sql/Migrations/`.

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

## Výkonový základ (ADR-0015)

DbContext sa registruje cez **`AddDbContextPool`** (znovupoužitie inštancií) s
**`QueryTrackingBehavior.NoTracking` ako default** — čítania nedržia change-tracker stav. Pri
**load-modify-save** si vyžiadaj sledovanie explicitne:

```csharp
// čítanie (default, lacné):
var lang = await db.Languages.FirstOrDefaultAsync(x => x.Code == "sk", ct);

// úprava existujúcej entity:
var setting = await db.Settings.AsTracking().FirstAsync(x => x.Key == key, ct);
setting.Value = newValue;
await db.SaveChangesAsync(ct);
```

`Add` / `Update` / `Remove` sledujú konkrétnu entitu bez ohľadu na default.

## Tipy

- **Žiadne lazy loading** — vypnuté default. Používame explicit `Include`.
- **NoTracking je default** (ADR-0015) — pre zápis (load-modify-save) použi `.AsTracking()`.
- **Sériové migrácie cez release pipeline** — nikdy `EnsureCreated` v produkcii.
