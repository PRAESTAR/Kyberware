# Tok dát

Tento dokument popisuje, ako prechádza request systémom — od prehliadača cez WASM klienta, hostiteľa, Application a Infrastructure vrstvu až k databázam alebo externým systémom.

## Tok pre admin akciu (Web SPA)

```mermaid
sequenceDiagram
    autonumber
    participant U as Používateľ
    participant B as Prehliadač<br/>(WASM)
    participant W as Kyberware.Web
    participant App as Application
    participant Inf as Infrastructure
    participant DB as MS SQL / Mongo

    U->>B: navigácia / akcia
    B->>W: HTTP GET /api/admin/...
    W->>App: use-case (handler)
    App->>Inf: repozitár / služba (cez interface)
    Inf->>DB: SQL / Mongo dotaz
    DB-->>Inf: dáta
    Inf-->>App: doménové entity
    App-->>W: DTO (Kyberware.Shared)
    W-->>B: JSON
    B-->>U: render Razor komponentu
```

**Dôležité body:**

- WASM klient nikdy nevolá databázu priamo. Komunikuje len cez HTTP.
- Web hostiteľ vystavuje **iba admin endpointy** (`/api/admin/*`). Nikdy neobsahuje verejné integračné API.
- DTO sú definované v `Kyberware.Shared/Configuration/...` — rovnaký typ na strane servera aj klienta. Žiadne ručné mapovanie JSON.

## Tok pre externú integráciu (REST API)

```mermaid
sequenceDiagram
    autonumber
    participant E as Externý systém
    participant Api as Kyberware.Api
    participant App as Application
    participant Inf as Infrastructure
    participant DB as MS SQL / Mongo
    participant T as Tretia strana<br/>(externé API)

    E->>Api: HTTP request (s API kľúčom)
    Api->>App: command / query handler
    App->>Inf: repozitár alebo HTTP klient
    alt dáta z DB
        Inf->>DB: SQL / Mongo
        DB-->>Inf: dáta
    else volanie externého API
        Inf->>T: HTTP s Polly retry
        T-->>Inf: odpoveď
    end
    Inf-->>App: doménový výsledok
    App-->>Api: DTO
    Api-->>E: JSON / OpenAPI schema
```

## Princípy navrhovania

### 1. Závislosti smerujú dovnútra

Hostitelia (Web, Api) → Application → Domain. Infrastructure implementuje rozhrania definované v Application/Domain. Zobrazené ako [Architektúra → Prehľad](overview.md).

### 2. Žiadna domáca logika v controlleroch ani endpointoch

Controller / minimal-API endpoint je **iba HTTP adapter**. Validácia, autorizácia, business pravidlá → patria do Application vrstvy.

```csharp title="Príklad: tenký endpoint"
adminGroup.MapGet("/configuration", async (
    IAdminConfigurationQuery query,
    CancellationToken ct) =>
{
    var view = await query.GetAsync(ct);
    return Results.Ok(view);
});
```

### 3. Result pattern namiesto výnimiek pre business chyby

Doménové chyby sa nehádžu ako `Exception`. Vrátia sa ako `Result<T>` z `Kyberware.Shared.Results`.

```csharp
var result = await _service.DoSomethingAsync(ct);
return result.IsSuccess
    ? Results.Ok(result.Value)
    : result.Error!.Kind switch
    {
        AppErrorKind.NotFound  => Results.NotFound(result.Error),
        AppErrorKind.Validation => Results.BadRequest(result.Error),
        _                       => Results.Problem(result.Error.Message),
    };
```

### 4. CancellationToken všade

Každá asynchrónna operácia v Application a Infrastructure prijíma `CancellationToken`. Endpoint ho dostane z ASP.NET Core a propaguje ďalej.

### 5. Žiadne `appsettings` priamo v Domain alebo Application

Konfigurácia sa číta v hostiteľoch a injektuje cez `IOptions<T>` do Infrastructure služieb (napríklad `MongoOptions`). Application a Domain o `appsettings.json` nevedia.
