# ADR-0017: Verziovanie — platforma, moduly a interné dimenzie

* **Status:** prijaté (doktrína; implementácia registra s prvým modulom)
* **Dátum:** 2026-07-02
* **Autor:** MAGØRS, organisation.

## Kontext

Kyberware `1.0.0` je **Core — základný kameň**: jadro platformy (Domain, Application,
Infrastructure, Shared, `Kyberware.Core` s MCP, `Kyberware.Security`, Hosting, Web, Web.Client, Api),
ktoré sa builduje z jedného solution a nasadzuje **ako jeden celok** na jeden server ([ADR-0005](0005-iis-windows-server-2019.md)).

Na platforme budú postupne vznikať **moduly** (biznis/integračné funkcionality). Každý modul sa
**vyvíja, vydáva a zapína nezávisle** od jadra — má teda vlastný životný cyklus. Potrebujeme
doktrínu verziovania **skôr, než vznikne prvý modul**, aby sa pravidlá nedotvárali spätne.

Riadiaci princíp: **verziuj podľa životného cyklu, nie podľa priečinka.** Samostatnú verziu má
dostať len to, čo sa vydáva/nasadzuje nezávisle.

## Rozhodnutie

### 1. Platforma (jadro) — jedno SemVer pre celý produkt

- Jediný zdroj pravdy: `Directory.Build.props` → `<Version>` (vštepí sa do všetkých assemblies),
  zrkadlené v `version.json` (+ `sourceCommit`) a v DB seede `SystemInfo.AppVersion`.
- Projekty jadra (`Kyberware.Core`, `Kyberware.Security`, …) **nemajú individuálne verzie** —
  v produkcii sa nikdy nemôžu „rozísť", buildujú a nasadzujú sa spolu. Per-projekt verzie by boli
  údržba bez úžitku.
- Výnimka nastane, len ak sa niektorá knižnica **extrahuje ako samostatný NuGet balík** (napr.
  `Kyberware.Security` pre iné projekty) — vtedy dostane vlastné SemVer (override `<Version>`
  v csproj); vznikne o tom nové ADR.

### 2. Moduly — každý modul má vlastné SemVer

- **Každý modul má vlastnú SemVer verziu** nezávislú od verzie platformy (vrátane pred-vydaní
  so suffixom, rovnaká konvencia ako platforma — bez `v` prefixu, žiadny „channel").
- **Kompatibilitný kontrakt:** modul deklaruje rozsah verzií jadra, s ktorým funguje
  (SemVer range, napr. *vyžaduje Core `>= 1.0` a `< 2.0`*). **Major bump platformy = potenciálny
  breaking pre moduly**; minor/patch platformy moduly nesmie rozbiť.
- **Register modulov v DB** — tabuľka `Modules` (dvojička `SystemInfo`, ale per modul):
  `Id` (stabilný kód modulu), `Name`, `Version`, `MinCoreVersion`/`MaxCoreVersion` (kompatibilita),
  `SchemaVersion` (ak modul vlastní DB objekty), `Enabled`, `InstalledAtUtc`, `UpdatedAtUtc`.
  Platforma pri štarte overí kompatibilitu registrovaných modulov s vlastnou verziou (fail-fast
  pre nekompatibilný zapnutý modul).
- **DB objekty modulu**: modul vlastní svoje tabuľky (prefixované/oddelené), migruje si ich sám
  a ich verziu drží vo vlastnom `SchemaVersion` — nezávisle od `SystemInfo.SchemaVersion` jadra.
- **Viditeľnosť**: zoznam modulov + verzií vystaví admin API (`/api/admin/modules`, za loginom)
  a zobrazí admin SPA. Každý modul má **vlastnú sekciu v CHANGELOGu** (alebo vlastný changelog).
- **Načasovanie implementácie**: tabuľka `Modules`, endpoint a kompatibilitná kontrola sa
  implementujú **s prvým reálnym modulom** (žiadna mŕtva infraštruktúra vopred) — táto doktrína
  je však záväzná od `1.0.0`.

### 3. Interné dimenzie s vlastným životným cyklom (už existujú)

| Dimenzia | Kde | Kedy rastie |
| --- | --- | --- |
| Verzia produktu | `Directory.Build.props`, `version.json`, `SystemInfo.AppVersion` | s releasom platformy |
| Schéma DB jadra | `SystemInfo.SchemaVersion` | s EF migráciami jadra ([ADR-0013](0013-initial-database-schema.md)) |
| API kontrakt | `/api/v1` v URL | len pri breaking zmene API ([ADR-0016](0016-api-versioning-mobile.md)) |
| Kryptografia | CBOM (`reference/cbom.md`) | algoritmy sa menia configom ([ADR-0009](0009-post-quantum-readiness.md)) |
| Schéma DB modulu | `Modules.SchemaVersion` | s migráciami daného modulu (budúce) |
| MCP rule-set | — (budúce) | keď pravidlá/model prejdú do dát (ML.NET, [ADR-0014](0014-mcp-master-control-program.md)) |

## Dôsledky

### Pozitívne
- Moduly sa vyvíjajú a vydávajú nezávisle; jasný kompatibilitný kontrakt s jadrom.
- Žiadna verziová byrokracia pre jadro (jedna verzia produktu).
- Fail-fast pri nekompatibilnom module — problém sa prejaví pri štarte, nie v runtime.

### Negatívne / riziká
- Kompatibilitná matica vyžaduje disciplínu: major bump platformy treba plánovať (deprecation
  okno pre moduly), moduly nesmú bezdôvodne dvíhať major.
- Register modulov je ďalšia systémová tabuľka na údržbu (migrácie jadra).

## Alternatívy

- **Jedna globálna verzia pre všetko vrátane modulov** — moduly by nemohli vydávať nezávisle;
  každá zmena modulu by bumpovala celý produkt. Zamietnuté.
- **Per-projekt verzie aj pre jadro** (Core, Security, …) — žiadny nezávislý životný cyklus,
  verzie by sa buď vždy rovnali produktu, alebo bezvýznamne rozišli. Zamietnuté.
- **CalVer (kalendárne verzie) pre moduly** — nenesie kompatibilitnú sémantiku (major = breaking),
  ktorú pre kontrakt modul↔jadro potrebujeme. Zamietnuté.
