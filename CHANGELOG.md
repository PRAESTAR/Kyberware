# Changelog

Všetky podstatné zmeny v tomto projekte sú v tomto súbore.
Formát vychádza z [Keep a Changelog](https://keepachangelog.com/sk/1.1.0/),
projekt používa [SemVer](https://semver.org/lang/sk/).

## [Unreleased]

> Pripravované zmeny po `1.0.0-alpha`; release notes sa finalizujú v `release/` vetve pri bumpe verzie.

### Pridané
- **Microsoft SSO login** ([ADR-0010](docs/architecture/decisions/0010-web-sso-oidc.md)) — interaktívny
  server-side OIDC web-app login pre `Kyberware.Web` (default vypnuté; client secret mimo gitu).
- **MCP — Master Control Program** ([ADR-0014](docs/architecture/decisions/0014-mcp-master-control-program.md))
  — riadiace bezpečnostné jadro votkané do jadra (`Kyberware.Core`), **nie modul**:
  - **F1** — edge seam v `Passive` (pozoruje + loguje, nula vplyvu; `Off` = no-op), config `Mcp:Mode`.
  - **F2** — rule engine (known-bad signatúry: path traversal/scanner/secrets/SQLi/XSS, 5xx, 401/403)
    + risk scoring + alerting (`Mcp:AlertThreshold`).
  - **F3** — štatistická baseline per-subjekt (akumulované riziko v okne) + **soft throttle**: v `Active`
    request prekročivšieho subjektu throttle-ne (429), v `Passive` len odporúča.
  - **F4** — behaviorálny detektor (`IMcpBehavioralDetector`, **seam pre ML.NET**) + **hard block** (403) +
    **human-in-the-loop**: nezvratný lockdown sa nikdy neaplikuje automaticky (`McpActionPolicy`). ML.NET
    model odložený (žiadne tréningové dáta + váha závislosti `Microsoft.ML`).
  - **F5** — proaktívne: **honeypoty** + **canary tokeny** (riziko 100), **integrity self-check**
    (opt-in, SHA-256 kritických súborov) a **dashboard** dáta cez `GET /api/admin/mcp` (za loginom).
  - **Control plane** — ovládanie MCP **mimo SSO** cez **master heslo** (sealed Argon2id verifier,
    `Mcp:Control:Verifier` v `Local.json`/ENV): endpointy `/api/admin/mcp/control/*` (status, beh-time
    override režimu, **human-in-the-loop lockdown**). `Kyberware.Security` doplnené o Argon2id hasher.
- **Úvodná MS SQL schéma** ([ADR-0013](docs/architecture/decisions/0013-initial-database-schema.md)) —
  `SystemInfo` (verzia systému), `Settings` (DB-driven config), `Languages` + `LocalizedTexts`
  (i18n hybrid); EF migrácia `InitialSchema` + seed.
- **Príprava Google Analytics 4** ([ADR-0012](docs/architecture/decisions/0012-google-analytics-4.md))
  — config/DB-driven, consent-gated, default vypnuté.
- **Ochrana osobných údajov / GDPR** ([ADR-0011](docs/architecture/decisions/0011-data-protection-gdpr.md))
  — privacy-by-design guidelines (retencia, výmaz, consent).
- **Architektúrne diagramy** (Mermaid) — systémový kontext + MCP votkanie / tok obrany.
- **Príprava API pre mobil (iOS/Android)** ([ADR-0016](docs/architecture/decisions/0016-api-versioning-mobile.md))
  — verejné endpointy verzované pod `/api/v1`, **ProblemDetails** (RFC 7807), HTTPS+HSTS (iOS ATS /
  Android network security). Sprievodca `integrations/mobile-api.md` (Entra public client + PKCE, MSAL,
  redirect URI, OpenAPI). Auth ostáva JWT Bearer (Entra) — bez špeciálneho kódu.

### Zmenené
- **EF Core výkonový základ** ([ADR-0015](docs/architecture/decisions/0015-ef-core-performance-baseline.md))
  — `AddDbContextPool` + `NoTracking` default; rate limiter partituje na `IPAddress`;
  `reloadOnChange` len v Develop; `SensitiveValueMasker` bez `ToLowerInvariant`.

### Bezpečnosť
- Admin `configuration`/`info` endpointy nie sú anonymné v produkcii (mapujú sa len za loginom alebo
  v Develop); **úplná redakcia** tajomstiev v config dumpe.

### Testy
- Doplnené unit/audit testy: `KyberwareOptionsValidator`, EF NoTracking default,
  MCP (governor, edge seam, pravidlá, rule engine, baseline, detektor, control plane), Argon2id, API verzovanie.
- **Performance benchmarky** (`tests/Kyberware.Benchmarks`, BenchmarkDotNet) — MCP per-request réžia
  a Argon2id login; spúšťajú sa na vyžiadanie (nie v `run-tests.ps1`). Viď `development/benchmarks.md`.

## [1.0.0-alpha] - 2026-06-23

> ⚠️ **Alpha** — pridáva crypto-agilitu (post-quantum ready) ku kostre z pre-alpha.

### Pridané
- **Crypto-agilita / post-quantum ready** ([ADR-0009](docs/architecture/decisions/0009-post-quantum-readiness.md)):
  nový projekt `Kyberware.Security` — KEM a digitálne podpisy **za rozhraniami**, algoritmus sa
  vyberá cez config (`Security:Crypto`); **default klasické** (žiadna zmena správania).
  - Klasické: RSA-OAEP-3072 (KEM), ECDSA P-256 (podpis).
  - Post-kvantové: **ML-KEM-768** (FIPS 203), **ML-DSA-65** (FIPS 204) cez BouncyCastle.
  - **Hybrid KEM**: RSA + ML-KEM cez HKDF-SHA256.
  - Pure-managed → beží aj na **Windows Serveri 2019** (bez OS PQC podpory).
- Dokumentácia: ADR-0009, `development/cryptography.md`, `reference/cbom.md` (Crypto Bill of Materials).
- Audit/unit testy crypto-agility (round-tripy klasické + PQC + hybrid, config-driven výber providera).

## [1.0.0-pre-alpha] - 2026-06-22

> ⚠️ **Pre-alpha** — kostra platformy. Nie je určená na produkčné nasadenie;
> API, schémy a konfigurácia sa môžu meniť bez zachovania spätnej kompatibility.

### Architektúra
- Založený solution `Kyberware.slnx` na **.NET 10** s **Clean Architecture**
  (Domain, Application, Infrastructure, Shared) a tromi hostiteľmi.
- Centrálna správa balíkov (`Directory.Packages.props`) a spoločné build nastavenia
  (`Directory.Build.props`): `TreatWarningsAsErrors`, security analyzéry, NuGet audit.

### Hostitelia a API
- `Kyberware.Web` — ASP.NET Core hostiteľ; admin minimal-API
  (`/api/admin/health`, `/api/admin/info`, `/api/admin/configuration`).
- `Kyberware.Api` — samostatné REST API s natívnym OpenAPI dokumentom.
- Pre-alpha web: koreň a všetky ne-`/api` cesty vracajú prázdne **HTTP 200**
  (SPA dočasne vypnutá); dev port `1337`.

### Frontend
- Blazor WebAssembly SPA (admin UI) s **vlastným odľahčeným CSS** (`kw-` triedy);
  odstránený CSS framework Bulma (ADR-0007).

### Dáta
- EF Core 10 nad **MS SQL Server**; **MongoDB** cez `MongoDB.Driver` 3.9.0.

### Konfigurácia a logovanie
- Centrálny `config/kyberware.json` + typovaný `KyberwareOptions` s validáciou
  pri štarte (fail-fast). Lokálne tajomstvá cez `kyberware.Local.json` / ENV.
- Serilog: Console + File + Windows Event Log; `build-info.json` (verzia, commit, čas).

### Bezpečnosť
- **ADR-0008** secure-by-default: zdieľaný hardening `Kyberware.Hosting`
  (security headers, per-IP rate limiting → 429, vypnutá `Server` hlavička).
- Microsoft Entra SSO pripravené (vypnuté v configu), default-deny authz.
- `AnalysisModeSecurity=All`, NuGet audit a `dotnet list package --vulnerable` brána.

### Testy a kvalita
- Unit testy + integration/audit testy cez `TestServer` (bez Dockeru).
- `scripts/run-tests.ps1` — build + testy + dependency audit + log (Definition of Done).

### Branding a deployment
- Ikona Kyberware vložená do `.exe` (strom procesov/taskbar) + favicony (SPA, docs).
- Cieľ nasadenia: **standalone Windows Server 2019 + IIS** (ADR-0005); žiadny cloud/k8s.

### Dokumentácia a workflow
- Komplexná dokumentácia cez **MkDocs Material**; ADR-0001 – ADR-0008.
- **Git-flow** (master/develop + feature/release/hotfix), Conventional Commits.

[1.0.0-alpha]: https://github.com/PRAESTAR/Kyberware/releases/tag/1.0.0-alpha
[1.0.0-pre-alpha]: https://github.com/PRAESTAR/Kyberware/releases/tag/1.0.0-pre-alpha
