# Projekty v solution

Solution `Kyberware.slnx` obsahuje 13 projektov organizovaných do `src/` a `tests/`. Od
[ADR-0019](decisions/0019-desktop-client-architecture.md) je `Kyberware.Api` **jediný API
hostiteľ** — `Kyberware.Web` a `Kyberware.Web.Client` (browser Blazor WASM SPA) boli zrušené
v prospech natívneho desktop klienta `Kyberware.Desktop` (MAUI Blazor Hybrid, Windows-first).

## Mapa adresárov

```text
src/
├── Kyberware.Domain/          # doménové entity, IAggregateRoot, IRepository<T>
├── Kyberware.Application/     # use-cases, IDateTimeProvider, validácie
├── Kyberware.Core/            # jadro — MCP (riadiace bezpečnostné jadro), votkané do seamov
├── Kyberware.Infrastructure/  # EF Core, MongoDB, čas, integrácie
├── Kyberware.Security/        # crypto-agilita (KEM/podpis), post-quantum ready
├── Kyberware.Shared/          # Result<T>, AppError, DTO pre API ↔ klientov
├── Kyberware.Hosting/         # zdieľaný hardening (security headers, rate limiting)
├── Kyberware.Api/             # jediný API hostiteľ — verejné aj admin endpointy
├── Kyberware.Client/          # platformovo neutrálna klientská logika (HTTP, auth, offline cache)
└── Kyberware.Desktop/         # natívny klient — MAUI Blazor Hybrid, Windows-first (ADR-0019)

tests/
├── Kyberware.UnitTests/
├── Kyberware.IntegrationTests/
└── Kyberware.Benchmarks/      # BenchmarkDotNet — hot/bezpečnostné cesty (na vyžiadanie)
```

## Zhrnutie projektov

=== "Kyberware.Domain"

    **SDK:** `Microsoft.NET.Sdk` (class library)
    **Závislosti:** žiadne externé NuGet balíčky.

    Obsahuje:

    - `Common/Entity.cs` — bázová entita s `Id`, `CreatedAt`, `UpdatedAt`.
    - `Common/IAggregateRoot.cs` — marker pre agregátne korene.
    - `Abstractions/IRepository<T>` — generická abstrakcia repozitára.

=== "Kyberware.Application"

    **SDK:** `Microsoft.NET.Sdk` (class library)
    **Referuje:** Domain, Shared.
    **NuGet:** FluentValidation, Mapster, Microsoft.Extensions.* (DI/Logging/Options).

    Obsahuje:

    - `Abstractions/IDateTimeProvider.cs` — testovateľný čas.
    - `DependencyInjection.cs` — registrácia služieb cez `AddKyberwareApplication()`.

=== "Kyberware.Infrastructure"

    **SDK:** `Microsoft.NET.Sdk` (class library)
    **Referuje:** Application, Domain, Shared.
    **NuGet:** EF Core 10 (SqlServer), MongoDB.Driver 3, Polly, Microsoft.Extensions.Http.

    Obsahuje:

    - `Persistence/Sql/KyberwareDbContext.cs` — EF Core kontext nad MS SQL.
    - `Persistence/Mongo/MongoContext.cs` + `MongoOptions.cs` — wrapper nad `IMongoDatabase`.
    - `Time/SystemDateTimeProvider.cs` — predvolený čas.
    - `DependencyInjection.cs` — `AddKyberwareInfrastructure(IConfiguration)`.

=== "Kyberware.Shared"

    **SDK:** `Microsoft.NET.Sdk` (class library)
    **Závislosti:** žiadne (zámerne minimálne — referuje ho aj natívny klient, `Kyberware.Client`/`Kyberware.Desktop`).

    Obsahuje:

    - `Results/Result.cs`, `Result<T>` — Result pattern.
    - `Results/AppError.cs`, `AppErrorKind` — štandardizované chyby.
    - `Configuration/ApplicationInfoDto.cs`, `ConfigurationEntryDto.cs`, `ConfigurationViewDto.cs` — DTO pre admin endpointy.

=== "Kyberware.Security"

    **SDK:** `Microsoft.NET.Sdk` (class library)
    **Referuje:** žiadne projekty (samostatná krypto vrstva).
    **NuGet:** BouncyCastle.Cryptography (pure-managed PQC), Microsoft.Extensions.DependencyInjection.Abstractions, Options.

    Crypto-agilná vrstva (viď [ADR-0009](decisions/0009-post-quantum-readiness.md)) — algoritmus
    sa vyberá cez config, default klasické. Obsahuje:

    - `Abstractions/IKeyEncapsulationProvider.cs`, `ISignatureProvider.cs` — rozhrania.
    - `Classical/` — RSA-OAEP-3072 KEM, ECDSA P-256 podpis (.NET BCL).
    - `PostQuantum/` — ML-KEM-768 (FIPS 203), ML-DSA-65 (FIPS 204) cez BouncyCastle.
    - `Hybrid/HybridKemProvider.cs` — RSA + ML-KEM cez HKDF-SHA256.
    - `CryptoOptions.cs`, `CryptoServiceCollectionExtensions.cs` — `AddKyberwareCryptography()`.

    Detailný návod: [Vývoj → Kryptografia](../development/cryptography.md).

=== "Kyberware.Core"

    **SDK:** `Microsoft.NET.Sdk` (class library)
    **Referuje:** žiadne projekty (jadro — server-side kernel).
    **NuGet:** Microsoft.Extensions.* (Options + Configuration/DI/Logging Abstractions).

    **Jadro Kyberware — MCP** (Master Control Program, [ADR-0014](decisions/0014-mcp-master-control-program.md)).
    **Nie modul** — votkané do seamov, vždy zapojené, prepínané configom (`Mcp:Mode`). Obsahuje:

    - `Mcp/McpMode.cs`, `McpOptions.cs` — režim `Off / Passive / Active`.
    - `Mcp/IMcpGovernor.cs` + `PassiveMcpGovernor.cs` — F1: pozoruje, nikdy neblokuje.
    - `Mcp/McpSignal.cs` (bez PII), `IMcpAuditSink.cs` + `LoggerMcpAuditSink.cs`.
    - `Mcp/McpExecutionContext.cs` (AsyncLocal), `McpServiceCollectionExtensions.cs`.

    Detail: [MCP](mcp.md).

=== "Kyberware.Hosting"

    **SDK:** `Microsoft.NET.Sdk` (class library, `FrameworkReference Microsoft.AspNetCore.App`)
    **Referuje:** Core (MCP edge seam).

    Zdieľaný HTTP hardening pre oboch hostiteľov (viď [ADR-0008](decisions/0008-security-and-scalability-baseline.md)):

    - `SecurityHeadersExtensions.cs` — `UseKyberwareSecurityHeaders()` (CSP, X-Frame-Options, …).
    - `RateLimitingExtensions.cs` — `AddKyberwareRateLimiting()` (globálny per-IP limiter → 429).
    - `Mcp/McpMiddlewareExtensions.cs` — `UseKyberwareMcp()` (MCP edge seam, ADR-0014).

=== "Kyberware.Api"

    **SDK:** `Microsoft.NET.Sdk.Web`
    **Referuje:** Application, Core, Hosting, Infrastructure, **Security**, Shared.
    **NuGet:** Microsoft.AspNetCore.OpenApi (natívny v .NET 10), Microsoft.Identity.Web, Serilog.

    Jediný API hostiteľ ([ADR-0019](decisions/0019-desktop-client-architecture.md)) — verejné
    integračné endpointy aj admin API pre desktop klienta/mobil/partnerov. Obsahuje:

    - `Program.cs` — controllers + minimal-API admin skupina + OpenAPI dokument cez `AddOpenApi`.
    - `Controllers/HealthController.cs` — `GET /api/v1/health` (verejné endpointy sú verzované, ADR-0016).
    - `Endpoints/AdminInfoEndpoints.cs`, `AdminConfigurationEndpoints.cs`, `AdminMcpEndpoints.cs`,
      `AdminMcpControlEndpoints.cs` — `/api/v1/admin/*` (presunuté z bývalého `Kyberware.Web`).
    - `ClientCompatibility/ClientCompatibilityMiddlewareExtensions.cs` — kontrola minimálnej
      podporovanej verzie natívneho klienta (ADR-0019 bod 4).

=== "Kyberware.Client"

    **SDK:** `Microsoft.NET.Sdk` (class library, `net10.0` — žiadne MAUI závislosti)
    **Referuje:** Shared.
    **NuGet:** Microsoft.Extensions.Http.

    Platformovo neutrálna logika natívneho klienta (ADR-0019) — testovateľná z
    `Kyberware.UnitTests` bez MAUI workloadu. Obsahuje:

    - `Http/ClientVersionHandler.cs` — `X-Client-Version` hlavička (kompatibilita, ADR-0019 bod 4).
    - `Http/TokenAttachingHandler.cs` — `Authorization: Bearer`, funguje aj anonymne.
    - `Auth/IAccessTokenProvider.cs` — abstrakcia tichého získania tokenu (MSAL implementácia je v `Kyberware.Desktop`).
    - `Api/IKyberwareApiClient.cs` + `KyberwareApiClient.cs` — typovaný HTTP klient (`/api/v1/health`, `/api/v1/admin/info`).
    - `Configuration/ClientOptions.cs` — lokálna konfigurácia klienta (API adresa, Entra authority/clientId/scopes).
    - `Setup/SetupWizardService.cs` — validácia inštalačného wizarda (ADR-0019 bod 3), bez I/O.
    - `Offline/IOfflineCache.cs`, `OfflineAwareApplicationInfoProvider.cs` — cache-aside pre offline-read-only (ADR-0019 bod 5).

=== "Kyberware.Desktop"

    **SDK:** `Microsoft.NET.Sdk.Razor` (`UseMaui=true`), `net10.0-windows10.0.19041.0` (Windows-first, ADR-0019 bod 3)
    **Referuje:** Client, Shared.
    **NuGet:** Microsoft.Maui.Controls, Microsoft.AspNetCore.Components.WebView.Maui, Microsoft.Identity.Client (MSAL.NET), LiteDB, System.Security.Cryptography.ProtectedData.

    Natívny MAUI Blazor Hybrid hostiteľ — zámerne bez dashboard obrazoviek (dashboard UI sa rieši
    až vo finálnej verzii 1.0.0); vizuál v dizajnovom jazyku Claude appky (teplý canvas + koral,
    light/dark). Obsahuje:

    - `MauiProgram.cs` — DI: `ClientOptions`, MSAL public client, HTTP handlery, offline cache.
    - `App.xaml.cs` — okno + vlastný `TitleBar` (pripravený; renderuje sa až na zabalenom builde).
    - `Auth/MsalAccessTokenProvider.cs` — public client + PKCE (žiadny secret), silent + interaktívne prihlásenie.
    - `Configuration/ClientOptionsLoader.cs` — načíta/zapíše lokálnu konfiguráciu (`clientsettings.json` override v `FileSystem.AppDataDirectory`, bundlovaný placeholder ako fallback).
    - `Offline/LiteDbOfflineCache.cs`, `DpapiKeyProtector.cs` — LiteDB cache šifrovaná heslom chráneným Windows DPAPI.
    - `Components/LoadingGlobe.razor` + `wwwroot/index.html` splash — loading screen (rotujúca zemeguľa), plynulý pred/po-boot prechod.
    - `Components/Pages/Home.razor` — koreň klienta (zatiaľ loading screen, kým nebude dashboard).
    - `Components/Pages/SetupWizard.razor` — inštalačný wizard (uvítanie → licencia → adresa API servera → dokončenie).

    Detail: [Deployment → Natívny klient (desktop)](../deployment/desktop-client.md).

=== "tests/Kyberware.UnitTests"

    **NuGet:** xunit, FluentAssertions, NSubstitute.
    **Referuje:** Application, Client, Core, Domain, Security, Shared.

    Smoke testy pre `Result`/`AppError`, MCP, kryptografiu a natívneho klienta
    (`Client/` — HTTP handlery, offline cache-aside, wizard validácia — bez MAUI workloadu).

=== "tests/Kyberware.IntegrationTests"

    **NuGet:** xunit, Microsoft.AspNetCore.Mvc.Testing, Microsoft.EntityFrameworkCore.InMemory,
    Testcontainers.MsSql, Testcontainers.MongoDb.
    **Referuje:** Api, Core, Hosting, Infrastructure.

    Audit testy proti reálnemu hostiteľovi cez `WebApplicationFactory<T>` (napr. diagnostický gate,
    verzovanie API, kompatibilita klienta) + Testcontainers (Docker desktop required, zatiaľ nevyužité).

=== "tests/Kyberware.Benchmarks"

    **NuGet:** BenchmarkDotNet.
    **Referuje:** Core, Security.

    Mikro-benchmarky hot/bezpečnostných ciest (MCP rule engine, Argon2id) — spúšťajú sa na
    vyžiadanie, nie sú súčasťou `run-tests.ps1`. Detail: [Performance benchmarky](../development/benchmarks.md).

## Centrálna správa balíčkov

Verzie všetkých NuGet balíčkov sú pinnuté v `Directory.Packages.props` (Central Package Management). Csproj-y odkazujú balíčky bez `Version` atribútu.

Detailný zoznam: [Referencia → NuGet balíčky](../reference/nuget-packages.md).
