# Changelog

Všetky podstatné zmeny v tomto projekte sú v tomto súbore.
Formát vychádza z [Keep a Changelog](https://keepachangelog.com/sk/1.1.0/),
projekt používa [SemVer](https://semver.org/lang/sk/).

## [Unreleased]

### Bezpečnosť
- **OpenSSF Scorecard — periodický audit hygieny repozitára**
  ([ADR-0021](docs/architecture/decisions/0021-openssf-scorecard-audit.md)): snapshot k 1.0.0
  v README; audit sa spúšťa pri release (krok v `/release` runbooku) alebo kvartálne —
  **nie je DoD brána**, vyhodnocujú sa nálezy, nie číslo.
- Náprava nálezov prvého skenu: **Dependabot** (`.github/dependabot.yml` —
  nuget/github-actions/pip, týždenne, PR do `develop`), **`SECURITY.md`** (kanál na nahlásenie
  zraniteľnosti), **branch protection** na `master`/`develop` (blokovanie force-push a mazania;
  technické vynútenie doktríny) a bump minim docs toolchainu (`pillow>=12.3.0`,
  `cairosvg>=2.9.0` — PYSEC advisories).
- Bump `System.Security.Cryptography.Xml` na **10.0.10** — High advisory GHSA-mmjf-rqrv-855v
  zachytené NuGet audit bránou po presune vývoja na nový stroj.

## [1.0.0] - 2026-07-09

> **Core — základný kameň.** Prvé stabilné vydanie Kyberware: kompletné jadro platformy,
> natívny desktop klient (bez prehliadača) a správa používateľov, pripravené na nasadenie
> na **Windows Server 2019 + IIS**. Tento záznam zhŕňa **celú platformu** ako jeden celok
> (vývojové medzikroky sú doň zlúčené; repozitár začína od nuly touto verziou).

### Platforma a architektúra
- **.NET 10** solution `Kyberware.slnx` s **Clean Architecture** (Domain, Application,
  Infrastructure, Shared) + jadro **`Kyberware.Core`** (MCP, votkané do seamov, nie modul)
  a **jediný API hostiteľ** `Kyberware.Api` — obsluhuje verejné integračné API aj admin
  endpointy pre natívneho desktop klienta, mobil aj externých partnerov
  ([ADR-0019](docs/architecture/decisions/0019-desktop-client-architecture.md)).
- **Žiadny prehliadač — natívny klient.** `Kyberware.Desktop` (MAUI Blazor Hybrid,
  Windows-first) nahrádza browser web UI; `Kyberware.Client` nesie platformovo neutrálnu
  logiku (HTTP handlery, auth abstrakcia, offline cache) zdieľanú aj s budúcim mobilným klientom.
- Centrálna správa balíkov (`Directory.Packages.props`) a spoločné build nastavenia
  (`Directory.Build.props`): `TreatWarningsAsErrors`, security analyzéry, NuGet audit, deterministický build.

### Natívny klient — Kyberware.Desktop / Kyberware.Client
- **Autentifikácia** — public client + PKCE (MSAL.NET), žiadny client secret v appke;
  `Kyberware.Api` je čistý **JWT Bearer resource server** pre všetkých klientov rovnako
  ([ADR-0006](docs/architecture/decisions/0006-microsoft-entra-sso.md),
  [ADR-0019](docs/architecture/decisions/0019-desktop-client-architecture.md)).
- **Inštalačný wizard** — uvítanie → akceptácia licencie → adresa API servera → dokončenie;
  zapisuje lokálnu konfiguráciu mimo inštalačného balíčka appky.
- **Offline read-only cache** — LiteDB (pure-managed, embedded) šifrovaná heslom chráneným
  Windows DPAPI, cache-aside per pohľad; žiadne zápisy offline.
- **Verziovanie klienta** — vlastné SemVer nezávislé od platformy; prvé spoločné vydanie
  štartuje na rovnakom čísle ako jadro (**klient `1.0.0`**, ADR-0019 bod 4 to pripúšťa),
  ďalšie verzie sa môžu rozísť. Kompatibilita cez `/api/v1` kontrakt +
  `Client:MinSupportedVersion` (hlavička `X-Client-Version`, staršia verzia dostane
  `426 Upgrade Required`).
- **Auto-update cez Velopack** ([ADR-0020](docs/architecture/decisions/0020-client-auto-update-velopack.md)) —
  UX presne ako Claude appka: feed (interný IIS priečinok, `UpdateFeedUrl` v `clientsettings.json`)
  sa kontroluje pri štarte + každé 4 h, nová verzia sa **ticho stiahne na pozadí** a až potom sa
  vpravo hore objaví chip „Aktualizácia pripravená · Reštartovať" — apply výhradne kliknutím,
  nikdy automaticky. Fail-open (nedostupný feed appku nezhodí); pri vývoji/bez feedu vypnuté.
- **Delivery pipeline klienta** ([Delivery klienta](docs/deployment/client-delivery.md)) —
  tag `klient-X.Y.Z` → CI (`klient-release.yml`: kontrola zhody verzie s csproj, publish,
  `vpk pack` s delta balíčkom) → GitHub Release ako archív vydaní →
  `scripts/publish-client-feed.ps1` prenesie assety na interný IIS update feed.
- **CI/CD prehľad** ([CI/CD — automatizácia delivery](docs/deployment/ci-cd.md)) — mapa
  všetkých workflowov (build/docs/klient-release), delivery návody pre platformu, klienta aj
  docs, secrets, troubleshooting a zoznam zámerne manuálnych krokov (deploy do internej siete
  bez prístupu z CI).
- **Claude Code tooling** ([Vývoj → Claude Code](docs/development/claude-code.md)) — stránka
  kedy/prečo/ako použiť rozšírenia AI toolingu (`rules/`, `CLAUDE.local.md`, `.mcp.json`,
  hooks, `agents/`, `output-styles/`); pripravené šablóny (`CLAUDE.local.md.example`,
  `.claude/rules/README.md`) a gitignore vzor — nič sa nepridáva do zásoby, len pri spúšťači.
- **Vizuál v dizajnovom jazyku Claude appky** — teplý krémový canvas + koralový akcent + tmavý
  charcoal (light/dark podľa systému, CSS tokeny) a **úvodná obrazovka** s rotujúcou zemeguľou —
  `<canvas>` s **textúrovanou guľou** (procedurálny povrch: machová zeleň, piesočné pásma,
  zvírená hladina, lem pobrežia a polárne čiapky; Lambertovo tieňovanie; inverzná ortografická
  projekcia na pixel s predpočítanými poľami, takže beží plynulo bez WebGL; `wwwroot/js/globe.js`,
  pobrežia generované z Natural Earth skriptom `scripts/generate-world-map.py`). Splash je
  **vždy tmavý** s **bielou popiskou** a **červeným** plniacim sa pruhom — (`LoadingGlobe` +
  pred-boot splash v `index.html`, plynulý prechod) a nápisom **„UŽ ČOSKORO"**,
  ktorý **rotuje 9 svetovými jazykmi po 3 s** (sk, en, zh-Hans, ja, de, es, pt, ar, hi) synchronizovane
  s plniacim sa pruhom (čisté CSS, bez JS) — shell nič nenačítava, obsah (dashboard UI) príde
  ďalšou verziou cez auto-update.
- **Písmo [Noto Sans](https://fonts.google.com/noto/specimen/Noto+Sans)** (SIL OFL) v celom UI aj
  v dokumentácii. V klientovi **zabalené v appke** (`assets/fonts/`, variabilný TTF zdieľaný
  natívnou vrstvou aj WebView), nie z Google CDN — on-prem a offline-first klient nesmie závisieť
  od externého volania. Znaky pre CJK, arabčinu a dévanágarí nesú **subsetované fonty s ~28 KB**
  namiesto ~27 MB celých rodín. Text licencie OFL sprevádza font (`assets/fonts/OFL.txt`).
- **Shell bez navigačnej lišty** — jediné chrome je natívny `TitleBar` (značkové logo +
  wordmark); žiadne neaktívne ovládanie, ktoré by pôsobilo ako rozbitá appka. Navigácia príde
  s dashboard UI, ktoré ju naplní funkciou. Jediný aktívny prvok shellu je update chip vpravo hore.
- Značková ikona (červená lebka, priehľadné pozadie) na `.exe`, splash screene, taskbare aj
  MkDocs favicone. Unpackaged build nemá MSIX manifest, takže taskbar sa nastavuje za behu cez
  `AppWindow.SetTaskbarIcon` (Windows App SDK 1.7+) — `<ApplicationIcon>` rieši len `.exe`
  (Prieskumník, Alt+Tab); viď [Natívny klient](docs/deployment/desktop-client.md).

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
    (opt-in, SHA-256 kritických súborov) a **dashboard** dáta cez `GET /api/v1/admin/mcp` (za loginom).
  - **Control plane** — ovládanie MCP **mimo SSO** cez **master heslo** (hlavička `X-Mcp-Master`,
    sealed **Argon2id** verifier v `kyberware.Local.json`/ENV; prázdny verifier = control plane vypnutý).
    Endpointy `/api/v1/admin/mcp/control/*` (status, beh-time override režimu, human-in-the-loop **lockdown**).
  - **Hot path bez alokácií a bez zámkov** — edge seam beží na každom requeste, preto: baseline
    v 1-sekundových bucketoch s priebežným súčtom (O(1) zápis aj čítanie, ohraničená pamäť subjektu),
    lock-free status (Interlocked + ring buffer), `SearchValues` (SIMD) v pravidlách, `stackalloc`
    pseudonymizácia IP a zdrojovo generované `[LoggerMessage]`. Bežný request bez nálezu sa loguje
    ako `Debug` (duplikoval `UseSerilogRequestLogging`); signály s rizikom > 0 naďalej `Information`/`Warning`.
    Merané: [Architektúra → MCP → Výkon na hot pathe](docs/architecture/mcp.md).
- **Secure-by-default** ([ADR-0008](docs/architecture/decisions/0008-security-and-scalability-baseline.md)):
  zdieľaný hardening v `Kyberware.Hosting` (security headers, per-IP rate limiting → 429, vypnutá
  `Server` hlavička), **default-deny** authz, `AnalysisModeSecurity=All`, NuGet audit a
  `dotnet list package --vulnerable` ako build brána. Admin `configuration`/`info` endpointy nie sú
  anonymné v produkcii; **úplná redakcia** tajomstiev v config dumpe.

### Správa používateľov
- **Tabuľka `Users`** (prvá PII entita v systéme; `SchemaVersion` → 3 vrátane indexu
  `DisplayName` pre triedený admin výpis) s preferenciami UI
  (jazyk → FK na `Languages`, téma System/Light/Dark).
- **JIT provisioning** pri Entra logine ([ADR-0018](docs/architecture/decisions/0018-user-administration.md))
  — identita kotvená na stabilné `oid`, Entra je zdroj pravdy pre e-mail/meno, deaktivované
  konto prístup nedostane. Zatiaľ **každý prihlásený = SuperAdmin** (malý dôveryhodný interný
  okruh; granulárne role prídu s externými používateľmi).
- **Admin API** `/api/v1/admin/users` — stránkovaný zoznam (ADR-0008), aktivácia/deaktivácia,
  **tvrdý DELETE = GDPR právo na vymazanie**.
- GDPR povinnosti prvej PII entity splnené (ADR-0011): **RoPA §7.1** (oprávnený záujem, retencia
  30 dní po deaktivácii), **žiadne PII v logoch** (loguje sa len interné Id), audit testy
  (gate PII endpointu v produkcii, deaktivované konto, JIT upsert bez duplikátov).

### Bezpečnostný audit a závislosti (hĺbkový audit pred vydaním)
- **`NuGetAuditMode=all`** explicitne v `Directory.Build.props` — NuGet audit brána kontroluje
  aj tranzitívne balíčky (nespolieha sa na SDK default).
- **Opravená CVE-2026-49451 / GHSA-v5pm-xwqc-g5wc** (`Microsoft.OpenApi 2.0.0`, stack overflow cez
  cyklické schema referencie pri parsovaní OpenAPI dokumentu) — bump `Microsoft.AspNetCore.OpenApi`
  na `10.0.9` + explicitný tranzitívny pin `Microsoft.OpenApi` na `2.9.0` (patchnuté od `2.7.5`).
- Nová šablóna **`config/kyberware.Local.json.example`** — placeholder kľúče (SQL/Mongo connection
  string, Entra `ClientSecret`, MCP `Control:Verifier`) pre lokálne tajomstvá; žiadne reálne hodnoty.
- **CI (`docs.yml`)** beží na `master`/`develop`, spúšťa `mkdocs build --strict`.
- **Odstránené mŕtve balíčky**: `Swashbuckle.AspNetCore` (OpenAPI ide natívne cez
  `Microsoft.AspNetCore.OpenApi`), `FluentValidation.AspNetCore` (upstream opustený, v kóde sa
  nikde reálne nevolal) a **Blazor WebAssembly** balíčky (žiadny browser klient, ADR-0019) —
  menšia audit/CVE plocha.
- **Health endpoint hlási čisté SemVer** z `BuildInfo` (`GET /api/v1/health`) — nie 4-miestnu
  assembly verziu, ktorá stráca pred-vydaniové suffixy.
- **Diagnostický gate `/api/v1/admin/{info,configuration,mcp,users}`** — za loginom keď auth
  beží; v Development bez auth anonymne (lokálny vývoj); v produkcii bez auth sa nemapuje vôbec
  (404, žiadny únik). Kryté audit testami proti reálnemu hostiteľovi (`WebApplicationFactory`).
- **Všetky NuGet závislosti na najnovších overených verziách**:
  - `Microsoft.AspNetCore.*`, `Microsoft.Extensions.*`, `Microsoft.EntityFrameworkCore*`
    (→ `10.0.9`), `Microsoft.Identity.Web` (→ `4.11.0`), `Microsoft.Identity.Client` (→ `4.86.0`,
    MSAL.NET natívny klient), `Serilog` (→ `4.3.1`), `Polly` (→ `8.7.0`), `LiteDB` (→ `5.0.21`,
    offline cache), `Testcontainers.MsSql`/`MongoDb` (→ `4.12.0`);
  - major verzie overené jednotlivo (build + plná testovacia sada medzi každou):
    `FluentValidation` (→ `12.1.1`), `Mapster` (→ `10.0.10`), `Serilog.AspNetCore` (→ `10.0.0`),
    `Microsoft.NET.Test.Sdk` (→ `18.7.0`), `BenchmarkDotNet` (→ `0.15.8`);
  - `FluentAssertions` zámerne **ostáva na `7.0.0`** — v8+ vyžaduje komerčnú licenciu (Xceed).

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
  (i18n hybrid), `Users` (identita); EF migrácie `InitialSchema` + `AddUsers` so seedmi.

### API a integrácie
- `Kyberware.Api` — jediný hostiteľ, natívny OpenAPI dokument, verzované verejné endpointy.
- **Príprava API pre mobil (iOS/Android)** ([ADR-0016](docs/architecture/decisions/0016-api-versioning-mobile.md))
  — verejné endpointy verzované pod `/api/v1`, **ProblemDetails** (RFC 7807), HTTPS+HSTS (iOS ATS /
  Android network security). Rovnaký public client + PKCE model ako natívny desktop klient.
- HTTP klienti s **Polly** resilience, štandardizovaný `Result<T>`.

### Ochrana osobných údajov a analytika
- **GDPR** ([ADR-0011](docs/architecture/decisions/0011-data-protection-gdpr.md)) — privacy-by-design
  guidelines (minimalizácia, šifrovanie PII cez `Kyberware.Security`, žiadne PII v logoch, retencia,
  výmaz, consent). MCP signály neobsahujú PII. Prvá reálna PII entita (`Users`) plní všetky povinnosti.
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
  Argon2id, login gate, crypto-agility (klasické + PQC + hybrid round-tripy), API verzovanie, JIT
  provisioning, natívny klient (HTTP handlery, offline cache-aside, wizard validácia).
- `scripts/run-tests.ps1` — build + testy + dependency audit + log (Definition of Done; `OVERALL: OK`).

### Deployment a branding
- Cieľ nasadenia: **standalone Windows Server 2019 + IIS** ([ADR-0005](docs/architecture/decisions/0005-iis-windows-server-2019.md));
  **žiadny cloud / k8s / kontajnery**. In-process model, **jedna IIS aplikácia** (`Kyberware.Api`).
- Značková ikona Kyberware (`.exe`, taskbar, natívny klient, MkDocs favicon).
- Jednoduchý **návod na prvú inštaláciu**: [`deployment/first-install.md`](docs/deployment/first-install.md);
  kompletný od-nuly návod: [`deployment/windows-server-build-run.md`](docs/deployment/windows-server-build-run.md);
  natívny klient: [`deployment/desktop-client.md`](docs/deployment/desktop-client.md).

### Licencia
- **Proprietárna licencia** (SK + EN) — Copyright © 2026 **MAGØRS, organisation.**, všetky práva
  vyhradené; použitie/kopírovanie/distribúcia len s písomným súhlasom.

### Dokumentácia a workflow
- Komplexná dokumentácia cez **MkDocs Material**; ADR-0001 – ADR-0019 + architektonické diagramy
  (Mermaid: systémový kontext + MCP votkanie / tok obrany).
- **Doktrína verziovania** ([ADR-0017](docs/architecture/decisions/0017-module-versioning.md)) —
  platforma má jedno SemVer; **každý budúci modul má vlastné SemVer** + kompatibilitný kontrakt
  s jadrom (register `Modules` v DB + `/api/v1/admin/modules` sa implementuje s prvým modulom);
  natívny klient má tiež vlastné SemVer (rovnaký princíp). Interné dimenzie: schéma DB
  (`SchemaVersion`), API kontrakt (`/api/v1`), CBOM. Verzie appka **reportuje sama**
  (`/api/v1/admin/info`, DB `SystemInfo`) — neudržiavajú sa ručne v configu.
- **Guidelines pre vývoj** ([`development/guidelines.md`](docs/development/guidelines.md)) —
  záväzný one-pager pre každého codera: DoD checklist, povinné unit testy, verziovanie,
  bezpečnostné a škálovacie minimá, čo sa nerobí nikdy.
- **`.claude/` — vibecoding setup** — zdieľané inštrukcie pre AI agentov sa commitujú:
  `settings.json` (permissions pre build/test príkazy) + projektové **skills** `/release`
  (release runbook) a `/novy-modul` (modul podľa ADR-0017); osobný `settings.local.json`
  ostáva gitignored. Hlavný záväzný súbor je koreňový `CLAUDE.md`.
- **Git-flow** (master/develop + feature/release/hotfix), Conventional Commits.

### Známe obmedzenia
- **Dashboard UI sa zatiaľ neservuje** — natívny klient je zámerne headless shell (žiadne
  obrazovky nad admin API); dashboard príde vo finálnej UI fáze.
- **Balenie natívneho klienta** (MSIX/Velopack, code-signing, auto-update) čaká na rozhodnutie
  o certifikáte a hostingu update feedu — zatiaľ len `dotnet publish` (manuálna distribúcia).
- **SharePoint modul** ([ADR-0019](docs/architecture/decisions/0019-desktop-client-architecture.md)
  bod 6) sa realizuje ako samostatný modul, keď vznikne konkrétna potreba.
- Register modulov (`Modules` + `/api/v1/admin/modules`) sa implementuje s prvým modulom (ADR-0017).

[Unreleased]: https://github.com/PRAESTAR/Kyberware/compare/1.0.0...HEAD
[1.0.0]: https://github.com/PRAESTAR/Kyberware/releases/tag/1.0.0
