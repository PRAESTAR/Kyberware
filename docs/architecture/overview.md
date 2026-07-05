# Architektúra — prehľad

Kyberware používa **Clean Architecture** so štyrmi vrstvami a **tromi hostiteľmi**. Cieľ je oddeliť doménovú logiku od infraštruktúry a UI tak, aby sa dali nezávisle meniť, testovať a nasadzovať.

## Systémový kontext

Zatiaľ je to samotný systém **Kyberware** (s [MCP](mcp.md) jadrom vnútri), vedľa **dve databázy**
(MS SQL + MongoDB) a **verejné API**. Keď pribudnú moduly, dokreslíme ich sem ako súčasti vnútri
Kyberware.

```mermaid
flowchart LR
    Admin["Admin / klient<br/>Blazor WASM"]
    Partner["Externý partner<br/>integrácie"]
    subgraph KW["Kyberware — Windows Server 2019 + IIS"]
        direction TB
        Web["Kyberware.Web<br/>admin host + SPA"]
        Api["Kyberware.Api<br/>verejné REST API"]
        MCP{{"MCP — riadiace<br/>bezpečnostné jadro"}}
        Web -. cez MCP .- MCP
        Api -. cez MCP .- MCP
    end
    SQL[("MS SQL<br/>transakčné dáta")]
    Mongo[("MongoDB<br/>payloady · audit")]
    Admin --> Web
    Partner --> Api
    Web --> SQL
    Web --> Mongo
    Api --> SQL
    Api --> Mongo
```

## Vrstvy

```mermaid
graph TD
    UI[UI / Hosts<br/>Web, Web.Client, Api]
    APP[Application<br/>use-cases, services, DTO, validácie]
    DOM[Domain<br/>entity, hodnotové objekty]
    INF[Infrastructure<br/>EF Core, MongoDB, integrácie]
    SHR[Shared<br/>spoločné kontrakty, Result&lt;T&gt;]

    UI --> APP
    UI --> SHR
    APP --> DOM
    APP --> SHR
    INF --> APP
    INF --> DOM
    INF --> SHR
    UI -. registrácia DI .-> INF
```

### 1. Domain (`Kyberware.Domain`)

- **Bez závislostí** na žiadnych iných projektoch či externých knižniciach okrem BCL.
- Obsahuje: entity (`Entity`), agregátne korene (`IAggregateRoot`), abstrakcie repozitárov (`IRepository<T>`), hodnotové objekty, doménové služby, doménové výnimky.
- Pravidlo: ak vidíš `using Microsoft.EntityFrameworkCore;` v Domain, je to **chyba**.

### 2. Application (`Kyberware.Application`)

- Závisí od **Domain** a **Shared**.
- Obsahuje: use-cases (príkazy/dotazy), validátory (FluentValidation), DTO pre API odozvy, abstrakcie infraštruktúrnych služieb (napr. `IDateTimeProvider`).
- Registrácia: `services.AddKyberwareApplication()`.

### 3. Infrastructure (`Kyberware.Infrastructure`)

- Závisí od **Application**, **Domain** a **Shared**.
- Implementuje: EF Core `DbContext` (MS SQL), MongoDB klienti, HTTP klienti pre integrácie, `IDateTimeProvider`, externé služby.
- Registrácia: `services.AddKyberwareInfrastructure(configuration)`.

### 4. Shared (`Kyberware.Shared`)

- **Bez závislostí** na žiadnej inej Kyberware vrstve.
- Obsahuje primitívy zdieľané všade vrátane Blazor WASM klienta: `Result`, `Result<T>`, `AppError`, `AppErrorKind`, DTO posielané po sieti (`ConfigurationViewDto`, ...).
- Dôležité: **nikdy** sem nepridávaj entity ani EF Core typy — kompiloval by sa do WASM bundle a vyniesol by databázové schémy do prehliadača.

## Hostitelia

| Projekt | Port (dev) | Účel |
| --- | --- | --- |
| `Kyberware.Web` | 1337 / 7114 | ASP.NET Core hostiteľ — serveruje Blazor WASM + admin minimal-API |
| `Kyberware.Web.Client` | — | Blazor WebAssembly SPA (bundle servuje `Kyberware.Web`) |
| `Kyberware.Api` | 5084 / 7100 | REST API pre externé integračné rozhrania |

Detail jednotlivých projektov: [Projekty](projects.md).

## Smer závislostí

!!! warning "Pravidlá referencií medzi projektmi"
    - **Domain** nesmie referencovať nikoho.
    - **Shared** nesmie referencovať Domain ani Application (aby ostal použiteľný v WASM klientovi).
    - **Application** referencuje Domain + Shared.
    - **Infrastructure** referencuje Application + Domain + Shared.
    - **Hostitelia** (Web, Api) referencujú Application + Infrastructure + Shared.
    - **Web.Client** (WASM) referencuje **iba Shared** — nikdy nie Domain ani Infrastructure.

## Princípy

- **Hexagonal / Ports & Adapters** — Domain definuje porty (interfaces), Infrastructure ich implementuje.
- **CQRS-friendly** — Application vrstva je pripravená rozdeliť `Command`/`Query` keď to projekt bude potrebovať.
- **Result pattern** — žiadne výnimky pre business chyby; namiesto toho `Result<T>` z `Kyberware.Shared.Results`.
- **Configuration-first** — všetky externé závislosti (DB, Mongo, integrácie) cez `IOptions<T>` z `appsettings.json`.

## Bezpečnostné jadro (MCP)

Nad vrstvami stojí **MCP — Master Control Program**, riadiace bezpečnostné jadro **votkané do seamov**
každej vrstvy (HTTP edge, Application pipeline, dátové interceptory), nie samostatný modul. Sleduje
anomálie a vie zablokovať priame zásahy; prepína sa configom (`Off/Passive/Active`). **Domain ostáva
čistá** — MCP ju obchádza cez application a dátové seamy. Detail: [MCP](mcp.md) ·
[ADR-0014](decisions/0014-mcp-master-control-program.md).

## Ďalej

- [MCP — riadiace jadro](mcp.md) — bezpečnostný monitoring nad celým systémom.
- [Tok dát](data-flow.md) — ako prejde request cez vrstvy.
- [Architektúrne rozhodnutia (ADR)](decisions/index.md).
