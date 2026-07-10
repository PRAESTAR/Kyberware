# Tok dát

Tento dokument popisuje, ako prechádza request systémom — od natívneho klienta cez hostiteľa,
Application a Infrastructure vrstvu až k databázam alebo externým systémom.

## Tok pre admin akciu (natívny klient, ADR-0019)

```mermaid
sequenceDiagram
    autonumber
    participant U as Používateľ
    participant C as Natívny klient<br/>(desktop / mobil)
    participant Api as Kyberware.Api
    participant App as Application
    participant Inf as Infrastructure
    participant DB as MS SQL / Mongo

    U->>C: akcia v appke
    C->>Api: HTTPS GET /api/v1/admin/...<br/>(Bearer token, PKCE)
    Api->>App: use-case (handler)
    App->>Inf: repozitár / služba (cez interface)
    Inf->>DB: SQL / Mongo dotaz
    DB-->>Inf: dáta
    Inf-->>App: doménové entity
    App-->>Api: DTO (Kyberware.Shared)
    Api-->>C: JSON
    C-->>U: render UI
```

**Dôležité body:**

- Natívny klient **nikdy** nevolá databázu priamo — komunikuje výlučne cez HTTPS na `Kyberware.Api`
  (DB zostáva plne interná, ADR-0019).
- `Kyberware.Api` vystavuje verejné integračné API (`/api/v1/*`) **aj** admin endpointy
  (`/api/v1/admin/*`) — jeden hardenený vstup pre všetkých klientov.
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

Hostiteľ (`Kyberware.Api`) → Application → Domain. Infrastructure implementuje rozhrania definované v Application/Domain. Zobrazené ako [Architektúra → Prehľad](overview.md).

### 2. Žiadna domáca logika v controlleroch ani endpointoch

Controller / minimal-API endpoint je **iba HTTP adapter**. Validácia, autorizácia, business pravidlá → patria do Application vrstvy.

```csharp title="Príklad: tenký endpoint (skutočný kód — AdminUsersEndpoints)"
group.MapGet("/", async (IUserAdminService users, CancellationToken cancellationToken,
        int page = 1, int pageSize = 25) =>
    Results.Ok(await users.GetPageAsync(page, pageSize, cancellationToken)));
```

Abstrakcia (`IUserAdminService`) žije v Application, implementácia (dotazy, clamp stránkovania,
projekcie do DTO) v Infrastructure — endpoint nevie nič o EF Core ani DbContexte.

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
