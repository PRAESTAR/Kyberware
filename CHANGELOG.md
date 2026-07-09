# Changelog

Všetky podstatné zmeny v tomto projekte sú v tomto súbore.
Formát vychádza z [Keep a Changelog](https://keepachangelog.com/sk/1.1.0/),
projekt používa [SemVer](https://semver.org/lang/sk/).

## [Unreleased]

> **Natívny klient nahrádza browser web UI** ([ADR-0019](docs/architecture/decisions/0019-desktop-client-architecture.md)) — prvá fáza (backbone migrácia).

### Zmenené
- **`Kyberware.Web` a `Kyberware.Web.Client` zrušené** — celý solution má odteraz **jediný hostiteľ**, `Kyberware.Api`.
- Admin endpointy (`configuration`, `info`, `mcp`, `mcp/control/*`) presunuté z `Kyberware.Web` do
  `Kyberware.Api` pod **`/api/v1/admin/*`** — jeden hardenený vstupný bod pre verejné aj admin API.
- Health check zjednotený na `GET /api/v1/health` (starý `/api/admin/health` z `Kyberware.Web` zaniká).
- `ApplicationInfoDto` rozšírené o `MinSupportedClientVersion`.

### Pridané
- **`Client:MinSupportedVersion`** config + middleware — natívny klient posiela svoju verziu
  v hlavičke `X-Client-Version`; staršia verzia dostane `426 Upgrade Required`.

### Odstránené
- Blazor WebAssembly SPA a súvisiace balíčky (`Microsoft.AspNetCore.Components.WebAssembly`,
  `Microsoft.Authentication.WebAssembly.Msal`) z `Directory.Packages.props`.

> **Druhá fáza — natívny klient (scaffold).**

### Pridané
- **`Kyberware.Client`** (nový projekt, `net10.0`) — platformovo neutrálna logika natívneho
  klienta: HTTP handlery (`ClientVersionHandler`, `TokenAttachingHandler`), typovaný
  `IKyberwareApiClient`, `SetupWizardService` (validácia wizarda, ADR-0019 bod 3), offline
  cache-aside abstrakcia (`IOfflineCache`, `OfflineAwareApplicationInfoProvider`, ADR-0019 bod 5).
- **`Kyberware.Desktop`** (nový projekt, MAUI Blazor Hybrid, Windows-first) — holý shell bez
  dashboard UI: health check, prihlásenie cez MSAL.NET (public client + PKCE, ADR-0019 bod 2),
  inštalačný wizard (uvítanie → licencia → adresa API servera → dokončenie, ADR-0019 bod 3) a
  offline-read-only cache (LiteDB šifrovaná heslom chráneným Windows DPAPI, ADR-0019 bod 5).
- Klient má **vlastnú SemVer verziu** nezávislú od platformy (`0.1.0-pre-alpha`, ADR-0019 bod 4).

> **Správa používateľov** ([ADR-0018](docs/architecture/decisions/0018-user-administration.md)).

### Pridané
- **Správa používateľov** — tabuľka `Users` (**prvá PII entita**; migrácia `AddUsers`,
  `SchemaVersion` → 2) s preferenciami UI (jazyk → FK na `Languages`, téma System/Light/Dark).
  **JIT provisioning** pri Entra logine (identita kotvená na `oid`; Entra je zdroj pravdy pre
  e-mail/meno; deaktivované konto prístup nedostane). Zatiaľ **každý prihlásený = SuperAdmin**
  (interný nástroj; roly prídu s externými používateľmi). Admin API
  `/api/v1/admin/users` (stránkovaný zoznam, aktivácia/deaktivácia, **tvrdý DELETE = GDPR výmaz**).

### Bezpečnosť
- GDPR povinnosti prvej PII entity splnené (ADR-0011): **RoPA §7.1** (oprávnený záujem, retencia
  30 dní po deaktivácii), **žiadne PII v logoch** (loguje sa len interné Id), audit testy
  (gate PII endpointu v produkcii, deaktivované konto, JIT upsert bez duplikátov).

## [1.0.0] - 2026-07-02

> **Core — základný kameň.** Prvé stabilné vydanie Kyberware: kompletné jadro platformy
> pripravené na nasadenie na **Windows Server 2019 + IIS**. Tento záznam zhŕňa **celú platformu**
> ako jeden celok (skoršie vývojové snapshoty `pre-alpha`, `alpha` a `rc` sú doň zlúčené;
> repozitár začína od nuly touto verziou).

### Platforma a architektúra
- **.NET 10** solution `Kyberware.slnx` s **Clean Architecture** (Domain, Application,
  Infrastructure, Shared) + samostatné jadro **`Kyberware.Core`** a tri hostitelia
  (`Kyberware.Web` = WASM host + admin API, `Kyberware.Api` = REST API, `Kyberware.Hosting` = hardening).
- **Blazor WebAssembly** SPA (admin UI) s **vlastným odľahčeným CSS** (`kw-` triedy,
  bez frameworku — Bulma odstránená, [ADR-0007](docs/architecture/decisions/0007-no-css-framework.md)).
- Centrálna správa balíkov (`Directory.Packages.props`) a spoločné build nastavenia
  (`Directory.Build.props`): `TreatWarningsAsErrors`, security analyzéry, NuGet audit, deterministický build.

### Bezpečnostné jadro — MCP (Master Control Program)
- **MCP** ([ADR-0014](docs/architecture/decisions/0014-mcp-master-control-program.md)) — riadiace
  bezpečnostné jadro **votkané do jadra** (`Kyberware.Core`) a do seamov vrstiev, **nie modul**.
  Režim `Off/Passive/Active` cez config (`Mcp:Mode`); default `Passive` (pozoruje + loguje, nula vplyvu).
  - **Edge seam** — middleware v `Kyberware.Hosting` (IN screen / OUT observe), fast-path keď je MCP vypnuté.
  - **Rule engine** — known-bad signatúry (path traversal / scanner / secrets / SQLi / XSS), 5xx,
    401/403 → risk scoring + alerting (`Mcp:AlertThreshold`).
  - **Štatistická baseline** per-subjekt (akumulované riziko v okne) + **soft throttle** (429 v `Active`).
  - **Behaviorálny detektor** (`IMcpBehavioralDetector`, **seam pre ML.NET**) + **hard block** (403).
    **Human-in-the-loop**: nezvratný lockdown sa **nikdy** neaplikuje automaticky (`McpActionPolicy`);
    governor sám eskaluje max po reverzibilný Block. ML.NET model odložený (žiadne tréningové dáta).
  - **Proaktívna obrana** — **honeypoty** + **canary tokeny** (riziko 100), **integrity self-check**
    (opt-in, SHA-256 kritických súborov) a **dashboard** dáta cez `GET /api/admin/mcp` (za loginom).
  - **Control plane** — ovládanie MCP **mimo SSO** cez **master heslo** (hlavička `X-Mcp-Master`,
    sealed **Argon2id** verifier v `kyberware.Local.json`/ENV; prázdny verifier = control plane vypnutý).
    Endpointy `/api/admin/mcp/control/*` (status, beh-time override režimu, human-in-the-loop **lockdown**).
- **Secure-by-default** ([ADR-0008](docs/architecture/decisions/0008-security-and-scalability-baseline.md)):
  zdieľaný hardening v `Kyberware.Hosting` (security headers, per-IP rate limiting → 429, vypnutá
  `Server` hlavička), **default-deny** authz, `AnalysisModeSecurity=All`, NuGet audit a
  `dotnet list package --vulnerable` ako build brána. Admin `configuration`/`info` endpointy nie sú
  anonymné v produkcii; **úplná redakcia** tajomstiev v config dumpe.
- **Microsoft Entra SSO** ([ADR-0010](docs/architecture/decisions/0010-web-sso-oidc.md)) — interaktívny
  server-side OIDC web-app login pre `Kyberware.Web` (default vypnuté; client secret mimo gitu).

### Bezpečnostný audit a závislosti (hĺbkový audit pred vydaním)
- **`NuGetAuditMode=all`** explicitne v `Directory.Build.props` — NuGet audit brána kontroluje
  aj tranzitívne balíčky (nespolieha sa na SDK default). Toto hneď odhalilo skutočnú **High** CVE.
- **Opravená CVE-2026-49451 / GHSA-v5pm-xwqc-g5wc** (`Microsoft.OpenApi 2.0.0`, stack overflow cez
  cyklické schema referencie pri parsovaní OpenAPI dokumentu) — bump `Microsoft.AspNetCore.OpenApi`
  na `10.0.9` + explicitný tranzitívny pin `Microsoft.OpenApi` na `2.9.0` (patchnuté od `2.7.5`).
- Nová šablóna **`config/kyberware.Local.json.example`** — placeholder kľúče (SQL/Mongo connection
  string, Entra `ClientSecret`, MCP `Control:Verifier`) pre lokálne tajomstvá; žiadne reálne hodnoty.
- **CI (`docs.yml`) opravené** — spúšťalo sa na starých názvoch vetiev `main`/`devel`, takže sa
  v skutočnosti nikdy automaticky nespustilo; teraz beží na `master`/`develop`.
- **Odstránené mŕtve balíčky**: `Swashbuckle.AspNetCore` (OpenAPI ide natívne cez
  `Microsoft.AspNetCore.OpenApi`) a `FluentValidation.AspNetCore` (upstream opustený na `11.3.1`,
  v kóde sa nikde reálne nevolal) — menšia audit/CVE plocha.
- **Health endpointy hlásia čisté SemVer** z `BuildInfo` (`/api/admin/health`, `/api/v1/health`) —
  predtým 4-miestna assembly verzia (`1.0.0.0`), ktorá strácala pred-vydaniové suffixy.
  Nález zo živého smoke testu publish artefaktov.
- **Opravené 500 na diagnostike v Development** — `/api/admin/{info,configuration,mcp}` padali
  pri vypnutej auth (authorization metadáta bez `UseAuthorization` middleware). Gate sa teraz
  aplikuje **na úrovni skupiny v hostiteľovi**: za loginom keď auth beží; v Development bez auth
  anonymne; v produkcii bez auth sa nemapujú (fallback bez dát). Kryté novými **audit testami
  proti reálnemu hostiteľovi** (`WebApplicationFactory`, 6 testov — presne tento typ testu chýbal).
  Nález zo živého testu dev serverov.
- **Všetky NuGet závislosti na najnovších verziách** (stav k 2026-07-02):
  - patch/minor: `Microsoft.AspNetCore.*`, `Microsoft.Extensions.*`, `Microsoft.EntityFrameworkCore*`
    (→ `10.0.9`), `Microsoft.Identity.Web` (→ `4.11.0`), `Serilog` (→ `4.3.1`), `Serilog.Sinks.Console`
    (→ `6.1.1`), `Polly` (→ `8.7.0`), `Testcontainers.MsSql`/`MongoDb` (→ `4.12.0`),
    `xunit.runner.visualstudio` (→ `3.1.5`);
  - major (overené jednotlivo, build + 76/76 testov medzi každou): `FluentValidation` (→ `12.1.1`),
    `Mapster` (→ `10.0.10`), `Serilog.AspNetCore` (→ `10.0.0`), `Serilog.Settings.Configuration`
    (→ `10.0.1`), `Serilog.Sinks.File` (→ `7.0.0`), `Microsoft.NET.Test.Sdk` (→ `18.7.0`),
    `coverlet.collector` (→ `10.0.1`), `BenchmarkDotNet` (→ `0.15.8`, overené aj reálnym behom);
  - `FluentAssertions` zámerne **ostáva na `7.0.0`** — v8+ vyžaduje komerčnú licenciu (Xceed);
    okomentované v `Directory.Packages.props`, nech to niekto v budúcnosti nebumpne omylom.

### Kryptografia — crypto-agilita / post-quantum ready
- **`Kyberware.Security`** ([ADR-0009](docs/architecture/decisions/0009-post-quantum-readiness.md)):
  KEM a digitálne podpisy **za rozhraniami**, algoritmus sa vyberá cez config (`Security:Crypto`);
  **default klasické** (žiadna zmena správania).
  - Klasické: RSA-OAEP-3072 (KEM), ECDSA P-256 (podpis).
  - Post-kvantové: **ML-KEM-768** (FIPS 203), **ML-DSA-65** (FIPS 204) cez BouncyCastle.
  - **Hybrid KEM**: RSA + ML-KEM cez HKDF-SHA256. Pure-managed → beží aj na **Windows Serveri 2019**.
  - **Argon2id** password hasher (memory-hard) — sealed verifier pre MCP control plane master heslo.
- Crypto Bill of Materials: [`docs/reference/cbom.md`](docs/reference/cbom.md).

### Dáta a úvodná schéma
- EF Core 10 nad **MS SQL Server**; **MongoDB** cez `MongoDB.Driver`.
- **EF Core výkonový základ** ([ADR-0015](docs/architecture/decisions/0015-ef-core-performance-baseline.md))
  — `AddDbContextPool` + `NoTracking` default; `reloadOnChange` len v Develop.
- **Úvodná MS SQL schéma** ([ADR-0013](docs/architecture/decisions/0013-initial-database-schema.md)) —
  `SystemInfo` (verzia systému), `Settings` (DB-driven config), `Languages` + `LocalizedTexts`
  (i18n hybrid); EF migrácia `InitialSchema` + seed (1:1 prvý insert).

### API a integrácie
- `Kyberware.Api` — samostatné REST API s natívnym OpenAPI dokumentom.
- **Príprava API pre mobil (iOS/Android)** ([ADR-0016](docs/architecture/decisions/0016-api-versioning-mobile.md))
  — verejné endpointy verzované pod `/api/v1`, **ProblemDetails** (RFC 7807), HTTPS+HSTS (iOS ATS /
  Android network security). Sprievodca [`integrations/mobile-api.md`](docs/integrations/mobile-api.md)
  (Entra public client + PKCE, MSAL, redirect URI, OpenAPI). Auth ostáva JWT Bearer (Entra).
- HTTP klienti s **Polly** resilience, štandardizovaný `Result<T>`.

### Ochrana osobných údajov a analytika
- **GDPR** ([ADR-0011](docs/architecture/decisions/0011-data-protection-gdpr.md)) — privacy-by-design
  guidelines (minimalizácia, šifrovanie PII cez `Kyberware.Security`, žiadne PII v logoch, retencia,
  výmaz, consent). MCP signály neobsahujú PII.
- **Google Analytics 4** ([ADR-0012](docs/architecture/decisions/0012-google-analytics-4.md)) —
  config/DB-driven, consent-gated, default vypnuté.

### Konfigurácia, logovanie a prevádzka
- Centrálny `config/kyberware.json` + typovaný `KyberwareOptions` s validáciou pri štarte (fail-fast).
  Lokálne tajomstvá cez `kyberware.Local.json` / ENV — **žiadne tajomstvá v gite**.
- Serilog: Console + File + Windows Event Log; `build-info.json` (verzia, commit, čas).

### Výkon a škálovanie
- Cieľ **1M registrovaných na jednom serveri** (ADR-0008): async all-the-way, povinné stránkovanie,
  indexy, žiadne N+1, krátke transakcie, caching pre čítania.
- **Performance benchmarky** (`tests/Kyberware.Benchmarks`, BenchmarkDotNet) — MCP per-request réžia
  (rádovo stovky ns) a Argon2id login; spúšťajú sa na vyžiadanie (nie v `run-tests.ps1`).
  Viď [`development/benchmarks.md`](docs/development/benchmarks.md). Endpoint load testy prídu s prvými
  reálnymi biznis endpointmi.

### Testy a kvalita
- Unit testy + integration/audit testy cez **`TestServer`** (bez Dockeru): `KyberwareOptionsValidator`,
  EF NoTracking default, MCP (governor, edge seam, pravidlá, rule engine, baseline, detektor, control plane),
  Argon2id, login gate, crypto-agility (klasické + PQC + hybrid round-tripy), API verzovanie.
- `scripts/run-tests.ps1` — build + testy + dependency audit + log (Definition of Done; `OVERALL: OK`).

### Deployment a branding
- Cieľ nasadenia: **standalone Windows Server 2019 + IIS** ([ADR-0005](docs/architecture/decisions/0005-iis-windows-server-2019.md));
  **žiadny cloud / k8s / kontajnery**. In-process model, dvojica IIS aplikácií (Web + Api).
- Ikona Kyberware v `.exe` (strom procesov / taskbar) + favicony (SPA, docs).
- Jednoduchý **návod na prvú inštaláciu**: [`deployment/first-install.md`](docs/deployment/first-install.md);
  kompletný od-nuly návod: [`deployment/windows-server-build-run.md`](docs/deployment/windows-server-build-run.md).

### Licencia
- **Proprietárna licencia** (SK + EN) — Copyright © 2026 **MAGØRS, organisation.**, všetky práva
  vyhradené; použitie/kopírovanie/distribúcia len s písomným súhlasom. Nahrádza pôvodný MIT text
  (bol v rozpore so zámerom — MIT by dával každému držiteľovi kópie právo kód používať aj predávať).

### Dokumentácia a workflow
- Komplexná dokumentácia cez **MkDocs Material**; ADR-0001 – ADR-0017 + architektonické diagramy
  (Mermaid: systémový kontext + MCP votkanie / tok obrany).
- **Doktrína verziovania** ([ADR-0017](docs/architecture/decisions/0017-module-versioning.md)) —
  platforma má jedno SemVer; **každý budúci modul má vlastné SemVer** + kompatibilitný kontrakt
  s jadrom (register `Modules` v DB + `/api/admin/modules` sa implementuje s prvým modulom);
  interné dimenzie: schéma DB (`SchemaVersion`), API kontrakt (`/api/v1`), CBOM. Verzie appka
  **reportuje sama** (`/api/admin/info`, DB `SystemInfo`) — neudržiavajú sa ručne v configu.
- **Guidelines pre vývoj** ([`development/guidelines.md`](docs/development/guidelines.md)) —
  záväzný one-pager pre každého codera: DoD checklist, povinné unit testy, verziovanie,
  bezpečnostné a škálovacie minimá, čo sa nerobí nikdy.
- **`.claude/` — vibecoding setup** — zdieľané inštrukcie pre AI agentov sa commitujú:
  `settings.json` (permissions pre build/test príkazy) + projektové **skills** `/release`
  (release runbook) a `/novy-modul` (modul podľa ADR-0017); osobný `settings.local.json`
  ostáva gitignored. Hlavný záväzný súbor je koreňový `CLAUDE.md`.
- **Git-flow** (master/develop + feature/release/hotfix), Conventional Commits.

### Známe obmedzenia
- **Core je headless** — koreň webu zámerne vracia prázdne HTTP 200; **SPA admin UI sa zatiaľ
  neservuje** (zapne sa v ďalšej verzii cez `UseBlazorFrameworkFiles` + `MapFallbackToFile`).
  WASM bundle je už súčasťou publish artefaktov; beh sa overuje health endpointmi.
- Register modulov (`Modules` + `/api/admin/modules`) sa implementuje s prvým modulom (ADR-0017).

> **Vývojové míľniky (zlúčené do tohto vydania):** `pre-alpha` (kostra platformy, Clean
> Architecture + hostitelia) → `alpha` (crypto-agilita / PQC) → `rc` (MCP, mobil API, audit)
> → `1.0.0` (toto vydanie; história pred 1.0.0 žila v pôvodnom vývojovom repozitári).

[Unreleased]: https://github.com/PRAESTAR/Kyberware/compare/1.0.0...HEAD
[1.0.0]: https://github.com/PRAESTAR/Kyberware/releases/tag/1.0.0
