# Guidelines pre vývoj (záväzné)

Jedna stránka, ktorú si prečíta **každý coder** (človek aj AI agent) pred prvou úlohou.
Zrkadlí záväzné pravidlá z koreňového `CLAUDE.md` a odkazuje na detailné návody — pri
konflikte štýlu s rýchlosťou **vyhrávajú tieto pravidlá**.

## ✅ Definition of Done — úloha je hotová, len ak platí všetko

1. **Unit testy na každú zmenu** (`tests/Kyberware.UnitTests`) — happy path **aj** edge cases
   (validácia, error handling). Zmena s bezpečnostným dosahom má navyše **audit test**
   (`tests/.../Security`, TestServer, bez Dockeru). **Kód bez testov je neúplný.**
2. **Zelený test-log**: `pwsh ./scripts/run-tests.ps1` skončil **`OVERALL: OK`** (build + testy +
   dependency audit + log do `artifacts/test-logs/`). Bez toho sa nemerguje.
3. **Build čistý 0/0** — `TreatWarningsAsErrors`, `NuGetAudit` (**`NuGetAuditMode=all`** — aj
   tranzitívne balíčky), `AnalysisModeSecurity=All`, `dotnet list package --vulnerable` bez nálezu.
4. **Bezpečnosť a škálovanie** dodržané (nižšie).
5. **Dokumentácia v synchrone** — veľké rozhodnutie → **ADR**; nová docs stránka → aj do `nav`
   v `mkdocs.yml`; **CHANGELOG/release notes vždy doplnené**.
6. **Verzie podľa doktríny** (nižšie); commit messages podľa
   [Conventional Commits](git-workflow.md); PR vždy do `develop`.

Detaily: [Testovanie](testing.md) · [Konvencie](conventions.md) · [Git workflow](git-workflow.md).

## 🏷️ Verziovanie — kto má akú verziu a kedy sa bumpuje

Doktrína ([ADR-0017](../architecture/decisions/0017-module-versioning.md)): **verziuj podľa
životného cyklu, nie podľa priečinka**.

| Dimenzia | Kde je zapísaná | Kedy sa bumpuje |
| --- | --- | --- |
| **Platforma (jadro)** | `Directory.Build.props` `<Version>` (jediný zdroj pravdy) → `version.json`, DB `SystemInfo.AppVersion` | len v `release/`/`hotfix/` vetve |
| **Modul** (budúce) | vlastné SemVer v module + `Min/MaxCoreVersion` (kompatibilita s jadrom), DB register `Modules` | pri release daného modulu |
| **Schéma DB jadra** | DB `SystemInfo.SchemaVersion` | s každou EF migráciou jadra |
| **Schéma DB modulu** (budúce) | DB `Modules.SchemaVersion` | s migráciou daného modulu |
| **API kontrakt** | URL `/api/v1` ([ADR-0016](../architecture/decisions/0016-api-versioning-mobile.md)) | **len pri breaking zmene** API |
| **Kryptografia** | [CBOM](../reference/cbom.md) (algoritmy sa menia configom) | pri zmene algoritmov |

Pravidlá pre jadro a moduly:

- **Jadro nemá per-projekt verzie** (`Kyberware.Core`, `Kyberware.Security`, … zdieľajú verziu
  produktu) — builduje a nasadzuje sa ako jeden celok.
- **Každý modul má vlastné SemVer** nezávislé od platformy a **deklaruje rozsah kompatibility
  s jadrom** (napr. Core `>= 1.0, < 2.0`). Major bump platformy = potenciálny breaking pre moduly;
  minor/patch moduly rozbiť nesmie. Modul si vlastní svoje DB objekty aj ich migrácie.

### Kde zistím, čo appka aktuálne v sebe má (runtime manifest)

Verzie sa **neudržiavajú ručne v configu** (driftovali by) — appka ich **sama reportuje**:

| Zdroj | Čo ukáže |
| --- | --- |
| `GET /api/v1/admin/info` (za loginom) | verzia platformy, git commit, čas buildu, prostredie, stav auth |
| `GET /api/v1/health` (anonymné) | verzia + liveness |
| DB `SystemInfo` | verzia, ktorá nainštalovala schému + `SchemaVersion` |
| `GET /api/v1/admin/mcp` (za loginom) | režim a stav bezpečnostného jadra MCP |
| `GET /api/v1/admin/modules` (príde s prvým modulom) | **agregovaný zoznam všetkých modulov a ich verzií + kompatibilita** |

`config/kyberware.json` je na **nastavenia** (čo má appka robiť), nie na verzie (čo appka je).

## 🔒 Bezpečnosť — minimum, ktoré platí vždy

- **Default-deny** authz — nové endpointy chránené (`RequireAuthorization`), anonymné len výslovne.
- **Validuj každý vstup** (FluentValidation); EF Core len parametrizované; MongoDB len typové
  filtre (zákaz `$where`).
- **Žiadne tajomstvá v gite** — `config/kyberware.Local.json` (šablóna:
  `config/kyberware.Local.json.example`) alebo ENV.
- **Kryptografia len cez `Kyberware.Security`** ([ADR-0009](../architecture/decisions/0009-post-quantum-readiness.md)) — nikdy nehardcoduj algoritmy.
- **Žiadne PII v logoch** ([GDPR](data-protection.md), [ADR-0011](../architecture/decisions/0011-data-protection-gdpr.md)).
- Hardening je v `Kyberware.Hosting` — **nereplikuj** ho inde; MCP pravidlá viď
  [MCP](../architecture/mcp.md).
- **OpenSSF Scorecard** — periodický audit hygieny repozitára pri release (snapshot v README,
  [ADR-0021](../architecture/decisions/0021-openssf-scorecard-audit.md)); **nie je DoD brána** —
  vyhodnocujú sa jednotlivé nálezy, nie číslo.

## ⚡ Škálovanie — cieľ 1M používateľov na jednom serveri

**async all-the-way** (žiadne `.Result`/`.Wait()`) · **stránkovanie povinné** · indexy na každý
dotazovaný stĺpec · žiadne N+1 (projekcie) · DbContext pooling + NoTracking default
([ADR-0015](../architecture/decisions/0015-ef-core-performance-baseline.md)) — pri
load-modify-save `.AsTracking()`.

## 🤖 Vibecoding — práca s AI agentmi

- Záväzné inštrukcie pre AI žijú v koreňovom **`CLAUDE.md`** (zrkadlí túto stránku) a v **`.claude/`**:
  zdieľané `settings.json` (permissions pre build/test príkazy) a **projektové skills** —
  `/release` (release runbook) a `/novy-modul` (modul podľa [ADR-0017](../architecture/decisions/0017-module-versioning.md)).
- `.claude/settings.local.json` je osobný a **gitignored** — necommitovať.
- Pri zmene doktríny aktualizuj **túto stránku aj `CLAUDE.md`** (človek aj AI musia čítať to isté).

## 🚫 Čo sa nerobí nikdy

- Merge bez `OVERALL: OK`; umlčanie advisory cez `NuGetAuditSuppress`, keď existuje fix.
- `git push --force` na `master`/`develop`; bump verzie mimo `release/`/`hotfix/` vetvy.
- Docker/k8s/cloud návrhy — cieľ je **standalone Windows Server + IIS**
  ([ADR-0005](../architecture/decisions/0005-iis-windows-server-2019.md)), zámerne.
