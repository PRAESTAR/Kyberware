# ADR-0021: OpenSSF Scorecard — periodický audit hygieny repozitára

* **Status:** prijaté
* **Dátum:** 2026-07-25
* **Autor:** MAGØRS, organisation.

## Kontext

Existujúce brány kryjú **kód a závislosti** (NuGet audit s `TreatWarningsAsErrors`,
`AnalysisModeSecurity=All`, `dotnet list package --vulnerable`, testy — ADR-0008), ale hygienu
**repozitára a supply chainu okolo kódu** — branch protection, automatizované update-y závislostí,
security policy, zdravie GitHub Actions — systematicky nemeralo nič. Štandardný nástroj presne na
to je **OpenSSF Scorecard** (~18 checkov, každý 0–10).

Prvý sken (verzia platformy 1.0.0, Scorecard v5.5.0, 2026-07-25) dal celkové skóre **1.6/10**.
Na privátnom repozitári má však agregát obmedzenú výpoveď:

- časť checkov reportovala **falošné negatíva** (Scorecard cez API nevidel workflows, PR ani
  tokeny, hoci v repe sú — Dangerous-Workflow, Token-Permissions, Pinned-Dependencies, CI-Tests),
- časť má **štrukturálny strop** pre súkromný jednočlenný projekt (Code-Review pri self-merge,
  Contributors, CII badge, Fuzzing, Maintained pri histórii začínajúcej od 1.0.0).

Akčnú hodnotu mali **jednotlivé nálezy**: chýbajúci Dependabot, nechránené vetvy, chýbajúci
`SECURITY.md` a PYSEC advisories v minimách docs toolchainu. Snapshot výsledku je v README
(sekcia „Bezpečnostný audit — OpenSSF Scorecard").

## Rozhodnutie

1. **Scorecard je periodický manuálny audit, nie DoD brána.** Spúšťa sa pri každom release
   platformy (krok v `/release` runbooku) alebo aspoň kvartálne. Výsledok sa zapisuje ako
   snapshot do README. **Žiadny číselný prah** — vyhodnocujú sa jednotlivé akčné nálezy;
   agregátne skóre sa neinterpretuje.
2. **Náprava nálezov z prvého skenu** (vykonaná spolu s týmto ADR):
    - **Dependabot** (`.github/dependabot.yml`): ekosystémy `nuget` + `github-actions` + `pip`,
      týždenne, PR do `develop` (Git-flow) — napĺňa politiku automatických patch update-ov
      z [reference/nuget-packages.md](../../reference/nuget-packages.md).
    - **`SECURITY.md`** v koreni repa — kanál na nahlásenie zraniteľnosti; incident proces
      nadväzuje na [ADR-0011 §8](0011-data-protection-gdpr.md).
    - **Branch protection na `master`/`develop`** — blokovanie force-push a mazania vetvy
      (technické vynútenie doktríny „nikdy `git push --force`"). Zámerne **bez povinného PR
      review**, aby ostal funkčný Git-flow release (lokálny `--no-ff` merge + push do master).
    - **Bump minim docs toolchainu** (`requirements-docs.txt`): `pillow>=12.3.0`,
      `cairosvg>=2.9.0` — PYSEC advisories pripúšťané starými minimami; .NET kódu sa netýkali.

## Dôsledky

### Pozitívne

- Update-y závislostí chodia samé ako PR do `develop` — nález typu „CVE bump sa robil ručne
  po mesiacoch" sa neopakuje.
- Doktrína ne-force-push je vynútená technicky, nie len textom v CLAUDE.md.
- Auditná stopa hygieny repozitára per release v README; trend viditeľný v git histórii.

### Negatívne / pozn.

- Malá réžia pri release (jeden beh CLI + aktualizácia README snapshotu).
- Celkové skóre ostane nízke (štrukturálne stropy privátneho sólo repa) — akceptované,
  číslo sa nevyhodnocuje.
- Dependabot PR treba priebežne triediť (limit 10 otvorených pre nuget).

### Riziká

- Falošné negatíva na privátnom repe pretrvajú — preto sa interpretujú nálezy, nie agregát.
- Pri zmene GitHub plánu môže branch protection ticho zaniknúť — release sken to odhalí
  (check Branch-Protection).

## Alternatívy

- **`scorecard-action` v CI s číselnou bránou** — zamietnuté: na privátnom repe falošné
  negatíva, SARIF upload vyžaduje platené GitHub Advanced Security a číselný prah pre
  privátny sólo repo nemá výpoveď (šum, ktorý sa začne ignorovať).
- **Nerobiť nič** — zamietnuté: prvý sken odhalil reálne diery, ktoré existujúce brány
  (zamerané na kód) nevideli.
- **OpenSSF criticality_score** — meria význam projektu v open-source ekosystéme (prispievatelia,
  dependents), nie bezpečnosť; pre privátny proprietárny repo irelevantné.
