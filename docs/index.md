---
title: Kyberware
description: Integračná platforma postavená na .NET 10 — kompletná dokumentácia
---

# Kyberware

Integračná platforma pre prepojenie systémov s **plne klientským SPA admin rozhraním** a **REST API pre externé integrácie**, postavená na **.NET 10**, hostovaná na **Windows Server 2019 + IIS**.

!!! info "Stav projektu"
    **`1.0.0-rc.1` — Core (základný kameň).** Jadro platformy je ucelene zostavené a pripravené
    na nasadenie na Windows Server 2019 + IIS: Clean Architecture, bezpečnostné jadro **MCP**,
    crypto-agilita (post-quantum ready), úvodná MS SQL schéma a príprava API pre mobil. Ďalšie
    biznis funkcie sa pridávajú na vetvu `develop`. Po posledných úpravách sa `rc.1` premenuje na `1.0.0`.

## Kľúčové vlastnosti

<div class="grid cards" markdown>

- :material-language-csharp: **Full-stack C#**

    ---

    Frontend (Blazor WebAssembly) aj backend (ASP.NET Core) v jednom jazyku. Zdieľané DTO medzi klientom a serverom — typesafe end-to-end.

- :material-rocket-launch-outline: **Moderný SPA**

    ---

    Blazor WebAssembly s vlastným odľahčeným CSS (bez frameworku). Plnohodnotné single-page rozhranie bez postbackov, klientske routovanie.

- :material-database: **Dvojitá dátová vrstva**

    ---

    MS SQL Server pre relačné dáta cez EF Core a MongoDB pre dokumentové dáta cez MongoDB.Driver.

- :material-server: **IIS na Windows Server 2019**

    ---

    Štandardný enterprise hosting, in-process model, Serilog logy do Event Logu.

- :material-puzzle-outline: **Pripravené na integrácie**

    ---

    Samostatné API pre externé integračné rozhrania, HTTP klienti s Polly resilience, štandardizovaný `Result<T>`.

- :material-test-tube: **Testovateľné**

    ---

    xUnit, FluentAssertions, NSubstitute. Integration testy s Testcontainers pre MS SQL a MongoDB.

</div>

## Rýchla orientácia

| Hľadáš... | Pozri |
| --- | --- |
| Ako si naklonovať a spustiť projekt | [Vývoj → Začíname](development/getting-started.md) |
| Mapa projektov v solution | [Architektúra → Projekty](architecture/projects.md) |
| Prečo sme zvolili Blazor WASM | [ADR-0002](architecture/decisions/0002-blazor-wasm.md) |
| Prečo dva typy DB (SQL + Mongo) | [ADR-0004](architecture/decisions/0004-mssql-mongo-dual.md) |
| Ako pridať novú integráciu | [Integrácie → Pridanie integrácie](integrations/adding-integration.md) |
| Ako nasadiť na produkciu | [Deployment → IIS](deployment/iis.md) |
| Connection stringy a env premenné | [Referencia → Konfigurácia](reference/configuration.md) |

## Architektúra v skratke

```mermaid
flowchart LR
    Browser([Prehliadač])
    subgraph Server[Windows Server 2019 + IIS]
        WebHost[Kyberware.Web<br/>WASM host + admin API]
        WASM[Kyberware.Web.Client<br/>Blazor WebAssembly]
        ApiHost[Kyberware.Api<br/>REST API]
        subgraph Layers[Doménové vrstvy]
            App[Application]
            Domain[Domain]
            Infra[Infrastructure]
            Shared[Shared]
        end
    end
    SQL[(MS SQL)]
    Mongo[(MongoDB)]
    External[Externé systémy]

    Browser -- HTTPS --> WebHost
    WebHost -- statické WASM bundle --> Browser
    Browser <-. JSON / API .-> WebHost
    Browser <-. JSON / API .-> ApiHost
    WebHost --> App
    ApiHost --> App
    App --> Domain
    App --> Shared
    Infra --> App
    Infra --> Domain
    Infra --> SQL
    Infra --> Mongo
    External <-. HTTP .-> ApiHost
```

Detaily: [Architektúra → Prehľad](architecture/overview.md).

## Konvencie tejto dokumentácie

- **ADR** = *Architecture Decision Record*. Každé významné rozhodnutie má vlastný číslovaný dokument v `docs/architecture/decisions/`.
- Príklady kódu sú v **C# 13 / .NET 10** ak nie je uvedené inak.
- Cesty k súborom sú relatívne k root-u repozitára (napr. `src/Kyberware.Web/Program.cs`).
- Slovenský jazyk pre vysvetľujúci text, **anglické technické termíny** (entity, repository, controller, ...) ostávajú originálne.
