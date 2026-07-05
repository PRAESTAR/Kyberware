# Kyberware

Integračná platforma postavená na **.NET 10**, hostovaná na **Windows Server 2019 + IIS**, s dátovou vrstvou nad **MS SQL Server** a **MongoDB**. Frontend je moderný **SPA postavený na Blazor WebAssembly** s **vlastným odľahčeným CSS** (bez externého frameworku). Externé integrácie sú vystavené ako samostatné REST **API**.

## Architektúra

Projekt používa Clean Architecture so štyrmi vrstvami a tromi hostiteľmi:

```
Kyberware.slnx
├── src/
│   ├── Kyberware.Domain
│   ├── Kyberware.Application
│   ├── Kyberware.Core          # jadro — MCP (riadiace bezpečnostné jadro)
│   ├── Kyberware.Infrastructure
│   ├── Kyberware.Security
│   ├── Kyberware.Shared
│   ├── Kyberware.Hosting
│   ├── Kyberware.Web
│   ├── Kyberware.Web.Client
│   └── Kyberware.Api
└── tests/
    ├── Kyberware.UnitTests
    ├── Kyberware.IntegrationTests
    └── Kyberware.Benchmarks       # BenchmarkDotNet — hot/bezpečnostné cesty (na vyžiadanie)
```

**Závislosti vrstiev:** Web/Api → Application → Domain ← Infrastructure → Application/Domain. Domain nemá žiadne externé závislosti. **Kyberware.Web.Client** (WASM) referencuje len `Kyberware.Shared` — nikdy nie Domain alebo Infrastructure (zaisťuje, že interná logika a connection stringy sa nikdy nedostanú do prehliadača).

**Bezpečnostné jadro — MCP (Master Control Program):** nad vrstvami stojí riadiace bezpečnostné jadro votkané do seamov každej vrstvy (nie samostatný modul), ktoré sleduje anomálie a vie blokovať priame zásahy. Prepína sa configom (`Off/Passive/Active`); ovládanie je mimo SSO cez jedno master heslo (sealed verifier, nikdy v zdrojáku). Detail: [`docs/architecture/mcp.md`](docs/architecture/mcp.md).

## Frontend (Blazor WebAssembly SPA)

- Plnohodnotné single-page rozhranie napísané v C# (zdieľané DTO s API → typesafe end-to-end)
- Build do statických súborov; servuje sa cez `Kyberware.Web` na IIS
- Smerovanie cez `<Router>` (klientske, bez postbackov)
- HTTP klienti:
  - **default** — volá host (`Kyberware.Web`) — admin endpointy
  - **`Kyberware.Api`** — pomenovaný klient pre verejné integračné API (CORS musí byť nakonfigurované)
- Stránky:
  - `/` — prehľad (`Home.razor`)
  - `/configuration` — interaktívny prehľad efektívnej konfigurácie s filtrovaním (citlivé hodnoty maskuje server)

## Technologický stack

| Oblasť | Voľba |
| --- | --- |
| Runtime | .NET 10 (`net10.0`) |
| SPA | Blazor WebAssembly (Microsoft.AspNetCore.Components.WebAssembly 10.0.7) |
| CSS | Vlastný odľahčený systém (`kw-` triedy, bez frameworku) |
| API | ASP.NET Core (controllers) + Microsoft.AspNetCore.OpenApi (natívne v .NET 10) |
| Relačná DB | MS SQL Server (EF Core 10) |
| Dokumentová DB | MongoDB (MongoDB.Driver) |
| Logovanie | Serilog (Console + File + EventLog) |
| Validácia | FluentValidation |
| Mapping | Mapster |
| Resilience | Polly (HTTP klienti) |
| Hosting | IIS na Windows Server 2019 |
| Testy | xUnit, FluentAssertions, NSubstitute, Testcontainers |

## Predpoklady pre vývoj

- **.NET SDK 10.0.203** (alebo novší 10.0.x — viď `global.json`)
- Windows + PowerShell
- Voliteľné: lokálne **MS SQL Server**, lokálne **MongoDB**

> Kompletné **minimálne požiadavky** (HW + SW pre produkciu aj vývoj):
> [`docs/deployment/requirements.md`](docs/deployment/requirements.md).

## Štart

```powershell
git clone https://github.com/PRAESTAR/Kyberware.git
cd Kyberware

# obnova a build
dotnet restore Kyberware.slnx
dotnet build   Kyberware.slnx

# spustenie WASM SPA + hostiteľa
dotnet run --project src/Kyberware.Web

# spustenie API (samostatne kvôli škálovateľnosti)
dotnet run --project src/Kyberware.Api

# testy
dotnet test Kyberware.slnx
```

> **Core 1.0.0 je headless** — koreň webu zámerne vracia prázdne HTTP 200 (SPA admin UI sa zapne
> v ďalšej verzii; WASM bundle je už súčasťou publish). Beh overíš cez `GET /api/admin/health`
> (Web) a `GET /api/v1/health` (Api).

## Konfigurácia

`Kyberware.Web` aj `Kyberware.Api` zdieľajú **jeden centrálny config `config/kyberware.json`** (typovaný a validovaný pri štarte):

- `Database:SqlServer:ConnectionString` — MS SQL connection string
- `Database:Mongo:ConnectionString`, `Database:Mongo:Database` — MongoDB
- `Serilog` — logovanie do konzoly, súborov (`logs/`) a Windows Event Logu

Citlivé hodnoty v lokálnom prostredí dávame do `config/kyberware.Local.json` (ignorované gitom) alebo cez environment variables.

`Kyberware.Web.Client/wwwroot/appsettings.json` (voliteľné) môže obsahovať `ApiBaseUrl` na nasmerovanie WASM-a na verejné API z iného hostu.

## Prihlásenie (Microsoft SSO)

`Kyberware.Web` má **interaktívny Microsoft Entra SSO login** cez server-side OpenID Connect ([ADR-0010](docs/architecture/decisions/0010-web-sso-oidc.md)). Riadi ho flag `Authentication:Enabled`:

- `false` (default) — web beží anonymne (prázdne 200).
- `true` — pri otvorení webu presmeruje na **Microsoft login**, po prihlásení vráti prázdne 200. „Všetci môžu všetko" (žiadne roly), `/api/admin/health` ostáva anonymné.

Zapnutie: zaregistruj Entra **web app** (redirect URI `…/signin-oidc`), daj `TenantId`/`ClientId` do configu a **`ClientSecret` do `config/kyberware.Local.json`** (nie do gitu), nastav `Authentication:Enabled = true`. Postup: [SSO návod](docs/development/sso-microsoft-entra.md).

## Admin endpointy

Hostiteľ `Kyberware.Web` vystavuje minimal-API:

| Metóda | Endpoint | Popis |
| --- | --- | --- |
| `GET` | `/api/admin/health` | Health check (verzia, prostredie, čas) |
| `GET` | `/api/admin/info` | Verzia, build (commit + čas), prostredie, stav SSO |
| `GET` | `/api/admin/configuration` | Efektívna konfigurácia s maskovanými citlivými hodnotami |
| `GET` | `/api/admin/mcp` | Stav MCP — režim, počítadlá, posledné signály (bez PII) |

WASM SPA ich konzumuje cez typovaný klient (`IConfigurationClient`).

**Control plane MCP** (`/api/admin/mcp/control/*`) je **mimo SSO** — ovláda sa jedným **master heslom** (hlavička `X-Mcp-Master`, Argon2id verifier v `kyberware.Local.json`/ENV). Umožňuje beh-time prepnúť režim a (human-in-the-loop) zapnúť/zrušiť **lockdown**. Detail: [MCP](docs/architecture/mcp.md).

## Deployment na IIS (Windows Server 2019)

> 🚀 **Rýchly štart prvej inštalácie:** [`docs/deployment/first-install.md`](docs/deployment/first-install.md)
> · 📘 **Kompletný návod od nuly** (inštalácia SDK, kompilácia a spustenie priamo na serveri):
> [`docs/deployment/windows-server-build-run.md`](docs/deployment/windows-server-build-run.md)

1. Nainštalovať **ASP.NET Core 10.0 Hosting Bundle**.
2. Publikovať každý hostiteľský projekt zvlášť:
   ```powershell
   dotnet publish src/Kyberware.Web -c Release -o publish/web
   dotnet publish src/Kyberware.Api -c Release -o publish/api
   ```
   Publish `Kyberware.Web` automaticky zabuduje WASM bundle z `Kyberware.Web.Client` cez project reference (`UseBlazorFrameworkFiles`).
3. V IIS vytvoriť dva site-y (alebo aplikácie pod jedným site-om) s pool-om typu **No Managed Code**.
4. Nastaviť identitu app pool-u tak, aby mala prístup k SQL / Mongo (Trusted_Connection alebo dedikovaný user).

## Vetvenie — Git-flow

| Vetva | Z čoho | Kam | Účel |
| --- | --- | --- | --- |
| `master` | — | — | produkčná; každý commit = otagovaný release, žiadna priama práca |
| `develop` | — | — | integračná; sem sa zlievajú features |
| `feature/<nazov>` | `develop` | `develop` | nová funkcionalita / modul |
| `release/<verzia>` | `develop` | `master` + `develop` | príprava release-u (jediný bump verzie) |
| `hotfix/<verzia>` | `master` | `master` + `develop` | urgentná oprava produkcie |

Pravidlá:

- PR vždy **do `develop`** (nie do `master`); pred mergeom `pwsh ./scripts/run-tests.ps1` → `OVERALL: OK`.
- Merge `release/`/`hotfix/` do `master` je **`--no-ff`** + **tag holým SemVer** — stabilné `1.0.0`,
  pred-vydania so suffixom `1.0.0-alpha`, `1.0.0-beta`, `1.0.0-rc.1` (bez `v` prefixu, žiadne pole „channel").
- **Nikdy `git push --force`** na `master`/`develop`.

Detaily: [`docs/development/git-workflow.md`](docs/development/git-workflow.md).

## Verziovanie

Doktrína ([ADR-0017](docs/architecture/decisions/0017-module-versioning.md)): **verziuj podľa
životného cyklu** — platforma má **jedno SemVer** pre celý produkt, **každý modul má vlastné
SemVer** + kompatibilitný kontrakt s jadrom (`Min/MaxCoreVersion`).

| Dimenzia | Kde | Kedy sa bumpuje |
| --- | --- | --- |
| Platforma (jadro) | `Directory.Build.props` → `version.json`, DB `SystemInfo.AppVersion` | len `release/`/`hotfix/` vetva |
| Modul (budúce) | vlastné SemVer + DB register `Modules` | release daného modulu |
| Schéma DB | DB `SystemInfo.SchemaVersion` (modul: `Modules.SchemaVersion`) | s EF migráciou |
| API kontrakt | URL `/api/v1` | len breaking zmena |
| Kryptografia | [CBOM](docs/reference/cbom.md) | zmena algoritmov (config-driven) |

**Čo appka aktuálne v sebe má, reportuje sama** (verzie sa neudržiavajú ručne v configu):
`GET /api/admin/info` (verzia, commit, build), `GET /api/admin/health`, DB `SystemInfo`;
s prvým modulom pribudne `GET /api/admin/modules` — agregovaný zoznam modulov a ich verzií.

> 📐 **Záväzné pravidlá pre každého codera** (DoD, testy, bezpečnosť, verziovanie):
> [`docs/development/guidelines.md`](docs/development/guidelines.md)

## Dokumentácia

Komplexná projektová dokumentácia (architektúra, ADR, integrácie, deployment, know-how) je v `docs/` a generuje sa cez **MkDocs Material**.

```powershell
# raz nainštalovať
pip install -r requirements-docs.txt

# lokálny dev server (auto-reload)
mkdocs serve
# → http://127.0.0.1:8000

# statický build
mkdocs build
# výstup: site/
```

Štruktúra dokumentácie:

- `docs/index.md` — úvod a rýchla orientácia
- `docs/architecture/` — Clean Architecture, vrstvy, projekty, ADR
- `docs/frontend/` — Blazor WASM, routing, komponenty, štýly
- `docs/backend/` — Web hostiteľ, API, Application, Domain
- `docs/data/` — MS SQL (EF Core), MongoDB
- `docs/integrations/` — vzory pre nové integrácie, HTTP klient s Polly
- `docs/deployment/` — IIS runbook, publish, Windows Server 2019
- `docs/development/` — getting started, konvencie, testovanie, git workflow
- `docs/reference/` — konfigurácia, NuGet balíčky, slovník pojmov

## Licencia

**Proprietárny softvér** — Copyright © 2026 **MAGØRS, organisation.** Všetky práva vyhradené.
Použitie, kopírovanie a distribúcia len s predchádzajúcim písomným súhlasom. Detail: [LICENSE](LICENSE).
