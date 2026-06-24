# Changelog

Všetky podstatné zmeny v tomto projekte sú v tomto súbore.
Formát vychádza z [Keep a Changelog](https://keepachangelog.com/sk/1.1.0/),
projekt používa [SemVer](https://semver.org/lang/sk/).

## [1.0.0-alpha] - 2026-06-22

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
