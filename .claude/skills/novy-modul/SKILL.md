---
name: novy-modul
description: Runbook pre vývoj nového Kyberware modulu podľa ADR-0017 — vlastné SemVer, kompatibilitný kontrakt s jadrom, register Modules, vlastné DB objekty, testy a docs. Použi pri zakladaní alebo úprave modulu.
---

# Nový modul (ADR-0017)

Moduly sú biznis/integračné funkcionality nad platformou. **Každý modul má vlastné SemVer**
nezávislé od verzie platformy. MCP nie je modul — je votkané v jadre (ADR-0014).

## Doktrína verziovania modulu

- Vlastné **SemVer** (konvencia ako platforma: bez `v`, pred-vydania so suffixom).
- **Kompatibilitný kontrakt:** modul deklaruje `MinCoreVersion`/`MaxCoreVersion` (napr. Core `>= 1.0, < 2.0`).
  Major platformy = potenciálny breaking pre moduly; minor/patch modul rozbiť nesmie.
- Modul **vlastní svoje DB objekty** (prefixované/oddelené), migruje si ich sám a ich verziu drží
  vo vlastnom `SchemaVersion` — nezávisle od `SystemInfo.SchemaVersion` jadra.

## Prvý modul navyše implementuje register (jednorazovo)

Podľa ADR-0017 (zatiaľ neexistuje — žiadna mŕtva infraštruktúra vopred):

1. Tabuľka **`Modules`**: `Id` (stabilný kód), `Name`, `Version`, `MinCoreVersion`, `MaxCoreVersion`,
   `SchemaVersion`, `Enabled`, `InstalledAtUtc`, `UpdatedAtUtc` (+ EF migrácia jadra, bump `SystemInfo.SchemaVersion`).
2. Endpoint **`GET /api/admin/modules`** (za loginom, `RequireAuthorization`) — agregovaný zoznam
   modulov, verzií a kompatibility; zobrazí admin SPA.
3. **Fail-fast kontrola pri štarte:** zapnutý modul nekompatibilný s verziou jadra = aplikácia
   nenaštartuje (jasná chybová hláška).

## Checklist modulu (DoD navyše k `docs/development/guidelines.md`)

- [ ] Vetva `feature/<nazov-modulu>` z `develop`; PR späť do `develop`.
- [ ] Vlastné SemVer + `Min/MaxCoreVersion` zapísané v registri `Modules`.
- [ ] Endpointy **default-deny** (`RequireAuthorization`); validácia vstupov (FluentValidation);
      MongoDB len typové filtre; EF parametrizované.
- [ ] Kryptografia len cez `Kyberware.Security`; **žiadne PII v logoch** (GDPR, ADR-0011);
      pri prvej PII entite: RoPA + retencia + výmaz + audit test.
- [ ] **Unit testy** (happy + edge) + **audit testy** pri bezpečnostnom dosahu; `run-tests.ps1` → `OVERALL: OK`.
- [ ] Docs stránka modulu + `mkdocs.yml` nav + **CHANGELOG sekcia modulu** (vlastné verzie);
      veľké rozhodnutie → ADR.
- [ ] Škálovanie: async all-the-way, stránkovanie, indexy, žiadne N+1 (ADR-0008/0015).
