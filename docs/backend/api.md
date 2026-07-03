# Kyberware.Api — verejné REST API

Projekt `Kyberware.Api` slúži ako **REST API pre externé integračné rozhrania** vrátane **natívnych mobilných aplikácií** (iOS/Android). Beží ako samostatný IIS site / app, aby sme ho mohli škálovať nezávisle od admin webového rozhrania.

!!! tip "Verzovanie a mobil"
    Verejné endpointy sú **verzované** pod `/api/v1` (napr. `/api/v1/health`), chyby sú **ProblemDetails**
    (RFC 7807) a transport je HTTPS+HSTS. Auth je JWT Bearer (Entra). Kompletný sprievodca pre mobil
    (PKCE, MSAL, redirect URI, ATS/network-security): [Mobilné API](../integrations/mobile-api.md),
    rozhodnutie [ADR-0016](../architecture/decisions/0016-api-versioning-mobile.md).

## Konfigurácia

`Program.cs` zaregistruje:

- **Serilog** s konfiguráciou z `appsettings.json`,
- `AddKyberwareApplication()` z Application vrstvy,
- `AddKyberwareInfrastructure(IConfiguration)` z Infrastructure vrstvy,
- **MVC controllers** + **OpenAPI** cez `AddOpenApi("v1", ...)`.

```csharp title="Program.cs (skrátené)"
builder.Services.AddKyberwareApplication();
builder.Services.AddKyberwareInfrastructure(builder.Configuration);
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApi("v1", options =>
{
    options.AddDocumentTransformer((document, _, _) =>
    {
        document.Info.Title = "Kyberware API";
        document.Info.Version = "v1";
        document.Info.Description = "REST API pre Kyberware platformu (integračné rozhrania).";
        return Task.CompletedTask;
    });
});

app.MapControllers();
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}
```

## OpenAPI dokument

V dev móde je dostupný na `/openapi/v1.json` (default cesta z `Microsoft.AspNetCore.OpenApi`). Pre interaktívne UI pridáme neskôr **Scalar** alebo **Redoc** (žiadny Swashbuckle, ostávame na natívnom OpenAPI).

## Existujúce endpointy

| Metóda | Cesta | Popis |
| --- | --- | --- |
| `GET` | `/api/v1/health` | Liveness check, vráti verziu (SemVer) a UTC čas |

Pribudnú integračné endpointy ako `/api/integrations/{id}/messages`, `/api/webhooks/{partner}` a podobne.

## Konvencie pre nové controllery

```csharp title="Príklad: IntegrationsController"
[ApiController]
[Route("api/[controller]")]
public sealed class IntegrationsController : ControllerBase
{
    private readonly IGetIntegrationByIdQuery _query;

    public IntegrationsController(IGetIntegrationByIdQuery query) => _query = query;

    /// <summary>
    /// Vráti detail integrácie podľa identifikátora.
    /// </summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(IntegrationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var result = await _query.ExecuteAsync(id, ct);
        return result.IsSuccess
            ? Ok(result.Value)
            : NotFound(result.Error);
    }
}
```

**Pravidlá:**

1. `sealed` triedy — controller nikdy nededíme.
2. Konštruktor injektuje **interfaces** z Application vrstvy.
3. Žiadna business logika v metóde — len volanie use-case-u + mapovanie na HTTP odpoveď.
4. `CancellationToken` parameter na konci.
5. `[ProducesResponseType]` pre OpenAPI a klient generovanie.
6. `///` XML komentáre — ovplyvňujú OpenAPI summary.

## Logovanie

Každý request je zalogovaný cez **`UseSerilogRequestLogging`**. Custom polia (correlation id, user) pridávame neskôr cez `LogContext.PushProperty`.

## Autentifikácia

V tomto bode **chýba** — pridáme keď definujeme model autorizácie pre integračných partnerov. Kandidáti:

- API key v hlavičke `X-Api-Key` (jednoduché, pre B2B integrácie).
- OAuth2 client credentials (ak partneri majú vlastné identity providery).
- mTLS (ak je to v scope IIS / network setup).

Rozhodnutie zachytíme v ADR keď bude prijaté.
