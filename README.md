# Kyberware

Interný informačný systém postavený na **.NET 10**, hostovaný na **Windows Server 2019 + IIS**, s dátovou vrstvou nad kombináciou **MS SQL Server** a **MongoDB**. Podľa [ADR-0019](docs/architecture/decisions/0019-desktop-client-architecture.md) nemá systém browser web UI — pripája sa naň **natívny klient** (plánovaný desktop klient cez MAUI Blazor Hybrid, mobil neskôr). Všetka integrácia a administrácia ide cez jeden hardenený REST **API**.

## Architektúra

Projekt používa Clean Architecture so štyrmi vrstvami a **jedným hostiteľom** (`Kyberware.Api`, ADR-0019):

```
Kyberware.slnx
├── src/
│   ├── Kyberware.Domain
│   ├── Kyberware.Application
│   ├── Kyberware.Core          
│   ├── Kyberware.Infrastructure
│   ├── Kyberware.Security
│   ├── Kyberware.Shared
│   ├── Kyberware.Hosting
│   └── Kyberware.Api
└── tests/
    ├── Kyberware.UnitTests
    ├── Kyberware.IntegrationTests
    └── Kyberware.Benchmarks       
```

**Závislosti vrstiev:** Api → Application → Domain ← Infrastructure → Application/Domain. Domain nemá žiadne externé závislosti.

**Bezpečnostné jadro — MCP (Master Control Program):** nad vrstvami stojí riadiace bezpečnostné jadro votkané do seamov každej vrstvy (nie samostatný modul), ktoré sleduje anomálie a vie blokovať priame zásahy. Prepína sa configom (`Off/Passive/Active`); ovládanie je mimo SSO cez jedno master heslo (sealed verifier, nikdy v zdrojáku). Detail: [`docs/architecture/mcp.md`](docs/architecture/mcp.md).

## Klient (natívny, bez prehliadača)

Podľa [ADR-0019](docs/architecture/decisions/0019-desktop-client-architecture.md) nahrádza browser
web UI natívny klient — technológia **MAUI Blazor Hybrid**, verejný OAuth klient (PKCE, žiadny
client secret v appke), komunikuje výlučne cez `Kyberware.Api`. Zatiaľ nezačaté (samostatná fáza);
UI/dashboard sa rieši až vo finálnej verzii `1.0.0`.

**Písmo:** celé UI (aj táto dokumentácia) používa
**[Noto Sans](https://fonts.google.com/noto/specimen/Noto+Sans)** (SIL Open Font License).
V klientovi je **zabalený v appke** (`assets/fonts/NotoSans.ttf`, variabilný TTF), nie načítaný
z Google CDN — klient je on-prem a offline-first, externé volanie by ho v odstrihnutej sieti
rozbilo. Licencia OFL vyžaduje, aby font sprevádzal jej text: `assets/fonts/OFL.txt`.

## Technologický stack

| Oblasť | Voľba |
| --- | --- |
| Runtime | .NET 10 (`net10.0`) |
| API | ASP.NET Core + Microsoft.AspNetCore.OpenApi |
| Klient (plánovaný) | MAUI Blazor Hybrid (ADR-0019) |
| Relačná DB | MS SQL Server |
| Dokumentová DB | MongoDB |
| Logovanie | Serilog |
| Validácia | FluentValidation |
| Mapping | Mapster |
| Resilience | Polly |
| Hosting | IIS na Windows Server 2019 |
| Testy | xUnit, FluentAssertions, NSubstitute, Testcontainers |
| Písmo (UI aj dokumentácia) | [Noto Sans](https://fonts.google.com/noto/specimen/Noto+Sans) (SIL OFL) |

## Predpoklady pre vývoj

- **.NET SDK 10.0.203** (alebo novší 10.0.x — viď `global.json`)
- Windows + PowerShell
- Voliteľné: lokálne **MS SQL Server**, lokálne **MongoDB**

> Kompletné **minimálne požiadavky** (hardvérové aj softvérové pre produkciu aj vývoj):
> [`docs/deployment/requirements.md`](docs/deployment/requirements.md).

## Štart

```powershell
git clone https://github.com/PRAESTAR/Kyberware.git
cd Kyberware

# obnova a build
dotnet restore Kyberware.slnx
dotnet build   Kyberware.slnx

# spustenie API (jediný hostiteľ, ADR-0019)
dotnet run --project src/Kyberware.Api

# testy
dotnet test Kyberware.slnx
```

Beh overíš cez `GET /api/v1/health`.

## Konfigurácia

`Kyberware.Api` číta **jeden centrálny config `config/kyberware.json`** (typovaný a validovaný pri štarte):

- `Database:SqlServer:ConnectionString` — MS SQL connection string
- `Database:Mongo:ConnectionString`, `Database:Mongo:Database` — MongoDB
- `Serilog` — logovanie do konzoly, súborov (`logs/`) a Windows Event Logu
- `Client:MinSupportedVersion` — minimálna podporovaná verzia natívneho klienta (SemVer)

Citlivé hodnoty v lokálnom prostredí dávame do `config/kyberware.Local.json` alebo cez environment variables.

## Prihlásenie (Microsoft SSO)

`Kyberware.Api` je **resource server** (JWT Bearer, `AddMicrosoftIdentityWebApi`, [ADR-0006](docs/architecture/decisions/0006-microsoft-entra-sso.md)). Natívny klient je **public client + PKCE** — rovnaký princíp ako mobil ([ADR-0016](docs/architecture/decisions/0016-api-versioning-mobile.md)), žiadny client secret v appke. Riadi ho flag `Authentication:Enabled`:

- `false` (default) — API beží anonymne.
- `true` — vyžaduje platný Bearer token na chránených endpointoch; `/api/v1/health` ostáva anonymné.

Zapnutie: zaregistruj Entru ako resource server + public client, daj `TenantId`/`ClientId`/`Audience` do configu, nastav `Authentication:Enabled = true`. Postup: [SSO návod](docs/development/sso-microsoft-entra.md).

## Admin endpointy

Hostiteľ `Kyberware.Api` vystavuje minimal-API pod `/api/v1/admin`:

| Metóda | Endpoint | Popis |
| --- | --- | --- |
| `GET` | `/api/v1/health` | Health check (verejné, anonymné) |
| `GET` | `/api/v1/admin/info` | Verzia, build, prostredie, stav SSO |
| `GET` | `/api/v1/admin/configuration` | Efektívna konfigurácia s maskovanými citlivými hodnotami |
| `GET` | `/api/v1/admin/mcp` | Stav MCP — režim, počítadlá, posledné signály |
| `GET` | `/api/v1/admin/users` | Stránkovaný zoznam používateľov (PII — len administrácia, ADR-0018) |

Skupina `/api/v1/admin/*` sa mapuje za loginom keď je auth zapnutá, v Development anonymne, v produkcii bez auth vôbec (404).

**Control plane MCP** (`/api/v1/admin/mcp/control/*`) je **mimo SSO** — ovláda sa jedným **master heslom** (hlavička `X-Mcp-Master`, Argon2id verifier v `kyberware.Local.json`/ENV). Umožňuje beh-time prepnúť režim a (human-in-the-loop) zapnúť/zrušiť **lockdown**. Detail: [MCP](docs/architecture/mcp.md).

## Deployment na IIS (Windows Server 2019)

> 🚀 **Rýchly štart prvej inštalácie:** [`docs/deployment/first-install.md`](docs/deployment/first-install.md)
> · 📘 **Kompletný návod od nuly** (inštalácia SDK, kompilácia a spustenie priamo na serveri):
> [`docs/deployment/windows-server-build-run.md`](docs/deployment/windows-server-build-run.md)

1. Nainštalovať **ASP.NET Core 10.0 Hosting Bundle**.
2. Publikovať jediný hostiteľský projekt:
   ```powershell
   dotnet publish src/Kyberware.Api -c Release -o publish/api
   ```
3. V IIS vytvoriť **jeden site** s pool-om typu **No Managed Code**.
4. Nastaviť identitu app pool-u tak, aby mala prístup k SQL / Mongo (Trusted_Connection alebo dedikovaný user).

## Vetvenie — Git-flow

| Vetva | Z čoho | Kam | Účel |
| --- | --- | --- | --- |
| `master` | — | — | produkčná; každý commit = otagovaný release, žiadna priama práca |
| `develop` | — | — | integračná; sem sa zlievajú features |
| `feature/<nazov>` | `develop` | `develop` | nová funkcionalita / modul |
| `release/<verzia>` | `develop` | `master` + `develop` | príprava release-u |
| `hotfix/<verzia>` | `master` | `master` + `develop` | urgentná oprava produkcie |

Pravidlá:

- PR vždy **do `develop`** (nie do `master`); pred mergeom `pwsh ./scripts/run-tests.ps1` → `OVERALL: OK`.
- Merge `release/`/`hotfix/` do `master` je **`--no-ff`** + **tag holým SemVer** — stabilné `1.0.0`,
  pred-vydania so suffixom `1.0.0-alpha`, `1.0.0-beta`, `1.0.0-rc.1`.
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
`GET /api/v1/admin/info` (verzia, commit, build), `GET /api/v1/health`, DB `SystemInfo`;
s prvým modulom pribudne `GET /api/v1/admin/modules` — agregovaný zoznam modulov a ich verzií.

> 📐 **Záväzné pravidlá pre každého codera** (DoD, testy, bezpečnosť, verziovanie):
> [`docs/development/guidelines.md`](docs/development/guidelines.md)

## Bezpečnostný audit — OpenSSF Scorecard

Snapshot k verzii **1.0.0** (sken 2026-07-25, Scorecard v5.5.0): celkové skóre **1.6/10**.
Číslo samotné je pre **privátny jednočlenný repozitár zavádzajúce** — časť checkov má
štrukturálny strop (self-merge PR, jediný prispievateľ, história zámerne od 1.0.0) a viacero
checkov na privátnom repe reportuje falošné negatíva (Scorecard nevidel workflows, PR ani
tokeny, hoci v repe sú). Hodnotu majú jednotlivé nálezy:

| Check | Skóre | Interpretácia pre Kyberware |
| --- | --- | --- |
| Vulnerabilities | 0 | 18× PYSEC advisory v **docs toolchaine** (`requirements-docs.txt` minimá `pillow`/`cairosvg`) — netýka sa .NET kódu; rieši sa bumpom minim |
| Dependency-Update-Tool | 0 | chýba `.github/dependabot.yml` (politika v [nuget-packages.md](docs/reference/nuget-packages.md) ho predpokladá) |
| Branch-Protection | 0 | `master`/`develop` bez technickej ochrany — na privátnom repe vyžaduje GitHub Pro |
| Security-Policy | 0 | chýba `SECURITY.md` |
| SAST | 0 | falošné negatívum — Roslyn security analyzéry (`AnalysisModeSecurity=All`) bežia v builde, Scorecard vidí len CodeQL v CI |
| License / Binary-Artifacts | 9 / 10 | v poriadku |
| Code-Review · Contributors · CII · Fuzzing · Maintained | 0–3 | štrukturálne stropy privátneho sólo repa — bez akčného záveru |

Scorecard **nie je súčasťou DoD brán** (meria hygienu repozitára, nie build — kód kryjú
prísnejšie brány: NuGet audit, `TreatWarningsAsErrors`, security analyzéry, testy). Doktrína
auditu a náprava nálezov z 1.0.0 (Dependabot, `SECURITY.md`, branch protection, bump minim
docs toolchainu): [ADR-0021](docs/architecture/decisions/0021-openssf-scorecard-audit.md).
Spúšťa sa manuálne pri release alebo kvartálne; nový výsledok zapíš sem ako ďalší snapshot:

```powershell
# binarka: https://github.com/ossf/scorecard/releases (windows_amd64)
$env:GITHUB_AUTH_TOKEN = (gh auth token)
.\scorecard.exe --repo=github.com/PRAESTAR/Kyberware --show-details
```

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
- `docs/backend/` — API hostiteľ, Application, Domain
- `docs/data/` — MS SQL (EF Core), MongoDB
- `docs/integrations/` — vzory pre nové integrácie, HTTP klient s Polly
- `docs/deployment/` — IIS runbook, publish, Windows Server 2019
- `docs/development/` — getting started, konvencie, testovanie, git workflow
- `docs/reference/` — konfigurácia, NuGet balíčky, slovník pojmov

## Licencia

**Proprietárny softvér** — Copyright © 2026 **MAGØRS, organisation.** Všetky práva vyhradené.
Použitie, kopírovanie a distribúcia len s predchádzajúcim písomným súhlasom. Detail: [LICENSE](LICENSE).
