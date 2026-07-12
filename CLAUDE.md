# Kyberware — záväzné inštrukcie (vrátane AI agentov)

Integračná platforma na .NET 10 (Blazor WASM, MS SQL + MongoDB). Centrálna správa balíkov
(`Directory.Packages.props`), spoločné build nastavenia (`Directory.Build.props`).

> [!IMPORTANT]
> **Tieto pravidlá majú NAJVYŠŠIU kritickú prioritu a platia AUTOMATICKY pre KAŽDÚ úlohu**
> (nová funkcionalita, modul, oprava, refactor). Nie sú voliteľné. Ak by si ich nevedel
> dodržať, povedz to **predtým**, než začneš — nikdy ich ticho neobíď. Pri konflikte so
> štýlom/rýchlosťou vyhráva táto stránka.

## ✅ Definition of Done — checklist pre KAŽDÚ úlohu

Úloha je „hotová" len ak platí **všetko** nižšie:

1. **Testy:** každá zmena má **unit testy** (`tests/Kyberware.UnitTests`); zmena s bezpečnostným
   dosahom má aj **audit test** (`tests/.../Security`). Kód bez testov je neúplný.
2. **Zelený test-log:** spustil si `pwsh ./scripts/run-tests.ps1` a skončil **`OVERALL: OK`**
   (exit 0). Bez toho sa neoznačuje za hotové ani sa nemerguje.
3. **Build je čistý 0/0:** `TreatWarningsAsErrors`, **NuGet audit**, `AnalysisModeSecurity=All`
   a `dotnet list package --vulnerable` musia byť **bez nálezu**.
4. **Bezpečnosť** (sekcia 🔒) a **škálovanie** (sekcia ⚡) dodržané.
5. **Dokumentácia v synchrone:** veľké rozhodnutie → **ADR**; nová docs stránka → aj do
   `nav` v `mkdocs.yml`; relevantný `docs/...` aktualizovaný.
6. **Necommituj/nepushuj** bez výslovného pokynu používateľa. Verziu **nebumpuj** (pozri nižšie).

## ⛔ Testy + test-log

1. **Každá** nová funkcionalita / modul / oprava **musí** mať unit testy. Pokrytie happy path
   aj edge cases (validácia, error handling).
2. **Všetky** testy musia zbehnúť **bez erroru** (max. *warning* pri kompilácii — `WarningsNotAsErrors`).
3. Pred dokončením úlohy spusti:

   ```powershell
   pwsh ./scripts/run-tests.ps1            # celé riešenie + dependency audit + log
   pwsh ./scripts/run-tests.ps1 -UnitOnly  # len unit testy (bez Dockeru)
   ```

   Skript skompiluje riešenie, spustí testy, urobí **dependency vuln audit** a vygeneruje **log**
   do `artifacts/test-logs/` (+ `latest.log`) s **verziou, dátumom** a výsledkom **každého** testu
   (**PASS / WARNING(skip) / ERROR + hláška**). Hotovo len ak `OVERALL: OK`.

Detaily a vzory: [`docs/development/testing.md`](docs/development/testing.md).

## 🔒 Bezpečnosť — secure by default (ADR-0008)

Systém **nesmie byť ľahko zraniteľný**. Pri každej zmene s bezpečnostným dosahom:

- **Default-deny** authz: nové endpointy sú chránené (`[Authorize]`/policy); anonymné len
  výslovne (napr. health). Entra SSO sa zapne pred prvým „ostrým" endpointom.
- **Validuj každý vstup** (FluentValidation). EF Core len parametrizované; **MongoDB len typové
  filtre — zákaz `$where`/server-side JS**.
- **Hardening je v `Kyberware.Hosting`** (security headers, rate limiting, `Server` off) — zapni ho
  v hostiteľovi, **nereplikuj** logiku inde.
- Nové bezpečnostné invarianty **kry audit testom** (TestServer, bez Dockeru).
- **Žiadne tajomstvá v zdrojákoch** (connection stringy, Entra secrety) — `kyberware.Local.json`
  (git-ignored) / ENV.
- **Kryptografiu rob cez `Kyberware.Security`** (crypto-agilné, ADR-0009) — nehardcoduj algoritmy;
  default klasické, PQC (ML-KEM-768 / ML-DSA-65 / hybrid) sa zapína cez config. PQC je
  pure-managed (BouncyCastle) → funguje aj na Windows Serveri 2019.
- **Osobné údaje / GDPR** (ADR-0011): privacy by design — minimalizácia, šifrovanie PII cez
  `Kyberware.Security`, **žiadne PII v logoch**, retencia + výmaz, consent (analytika).
  Pri prvej PII entite povinný RoPA + retention + výmaz + audit test. Viď
  [`docs/development/data-protection.md`](docs/development/data-protection.md).
- **MCP — riadiace bezpečnostné jadro** (ADR-0014): votkané do seamov (edge/app/dáta interceptory),
  **nie samostatný modul**; režim `Off/Passive/Active` cez config + DB `Settings`. Ovládanie MCP je
  **mimo SSO** (jedno master heslo) — heslo **nikdy v plaintexte/zdrojáku**, len sealed verifier
  (Argon2id cez `Kyberware.Security`), hodnota v `kyberware.Local.json`/ENV. Žiadne PII v logoch MCP.
  Default fail-open + human-in-the-loop pre nezvratné akcie. Viď [`docs/architecture/mcp.md`](docs/architecture/mcp.md).
- Bezpečnostné brány **musia byť čisté**: `NuGetAudit`, `AnalysisModeSecurity=All`,
  `dotnet list package --vulnerable`. Advisory **neumlčuj** cez `NuGetAuditSuppress`, pokiaľ
  neexistuje opravená verzia — radšej bumpni balík (verzie len v `Directory.Packages.props`).

## ⚡ Škálovanie — cieľ 1M registrovaných na jednom serveri (ADR-0008)

- **async all-the-way** (žiadne `.Result`/`.Wait()`).
- **Stránkovanie povinné** pre kolekcie (žiadne neohraničené `ToList`).
- **Indexy** pre každý dotazovaný stĺpec/pole; **žiadne N+1** (projekcie pre read).
- **EF Core výkonový základ** (ADR-0015): **DbContext pooling** + **NoTracking ako default**
  (čítania nealokujú change-tracker); pri load-modify-save použi **`.AsTracking()`**.
- Krátke transakcie, connection pooling, caching pre čítania kde dáva zmysel.
- Performance/load testy zavedieme **až s prvými reálnymi endpointmi** (princípy platia už teraz).

## 🪟 Deployment — výhradne standalone Windows Server + IIS

- Cieľ je **jeden Windows Server + IIS** (ADR-0005). **Žiadny cloud, Kubernetes ani kontajnery.**
- Windows-špecifické voľby sú **zámerné**, nie dlh: SQL `Trusted_Connection` (Integrated Auth),
  `Serilog.Sinks.EventLog`, File sink logov, IIS. Nenavrhuj Docker/k8s/„cloud-ready" zmeny.

## 🏷️ Verziovanie

- Verzia je **čisté SemVer** (`Directory.Build.props` → `<Version>` aj `version.json`).
  Stabilné releasy sú čisté SemVer (`1.0.0`); **pred-vydania majú SemVer suffix**
  (`-pre-alpha`, `-beta`, `-rc`) — **žiadne samostatné pole „channel"**. Aktuálne `1.0.0`.
- Verzia sa **bumpuje iba v `release/` alebo `hotfix/` vetve** (Git-flow, viď nižšie) —
  inde ju **nemeň** bez výslovného pokynu.
- `version.json` drží aj `sourceCommit` (pôvod snapshotu) — prepisuje sa pri každej verzii.
- **Moduly majú vlastné SemVer** nezávislé od platformy + kompatibilitný kontrakt s jadrom
  (ADR-0017); jadro per-projekt verzie **nemá**. Register `Modules` sa implementuje s prvým modulom.

## 🌿 Vetvy a release — Git-flow

Branch model je **Git-flow**. Detaily: [`docs/development/git-workflow.md`](docs/development/git-workflow.md).

| Vetva | Z čoho | Kam | Účel |
| --- | --- | --- | --- |
| `master` | — | — | produkčná, každý commit = otagovaný release; žiadna priama práca |
| `develop` | — | — | integračná, sem sa zlievajú features |
| `feature/<nazov>` | `develop` | `develop` | nová funkcionalita / modul |
| `release/<verzia>` | `develop` | `master` + `develop` | príprava release-u (jediný bump verzie) |
| `hotfix/<verzia>` | `master` | `master` + `develop` | urgentná oprava produkcie |

- PR vždy **do `develop`** (nie do `master`); pred mergeom **`run-tests.ps1` → `OVERALL: OK`**.
- Merge `release/`/`hotfix/` do `master` je **`--no-ff`** + **tag holým SemVer** (`1.0.0`, bez `v`).
- **Nikdy `git push --force`** na `master`/`develop`.

## Konvencie

- Kód aj dokumentácia v **slovenčine** (komentáre, commit messages, docs).
- C# štýl podľa `.editorconfig` a [`docs/development/conventions.md`](docs/development/conventions.md):
  file-scoped namespaces, `sealed` triedy, `var` kde je typ zrejmý, 4 medzery indent.
- Commit messages: [Conventional Commits](docs/development/git-workflow.md)
  (`feat:`, `fix:`, `refactor:`, `docs:`, `chore:` …); na konci `Co-Authored-By` riadok.
- Veľké rozhodnutia → **ADR** (`docs/architecture/decisions/`, + index + `mkdocs.yml` nav).
- PowerShell skripty píš **ASCII-only** a XML čítaj cez `XmlDocument.Load()` (Windows PowerShell 5.1
  aj PowerShell 7 musia fungovať rovnako).

## 🤖 `.claude/` — zdieľané inštrukcie pre AI (vibecoding)

- **Tento súbor (`CLAUDE.md`) je hlavný a záväzný**; `.claude/` ho dopĺňa nástrojmi:
  - `.claude/settings.json` — zdieľané permissions pre bežné dev príkazy (build/test/docs) — commituje sa;
  - `.claude/skills/` — projektové skills/runbooky: **`/release`** (release postup + bump verzie)
    a **`/novy-modul`** (modul podľa ADR-0017); pri týchto úlohách ich použi;
  - `.claude/settings.local.json` — osobný lokálny stav, **gitignored** (necommitovať).
- Pripravené rozšírenia (`rules/`, `CLAUDE.local.md`, `.mcp.json`, `agents/`…) a **kedy/prečo/ako**
  ich použiť: [`docs/development/claude-code.md`](docs/development/claude-code.md) —
  nič sa nepridáva „do zásoby", len pri spúšťači.
- Ľudský ekvivalent pravidiel: [`docs/development/guidelines.md`](docs/development/guidelines.md) —
  pri zmene doktríny aktualizuj **oba** (CLAUDE.md aj guidelines).

## Build & test (rýchla referencia)

```powershell
dotnet restore Kyberware.slnx
dotnet build   Kyberware.slnx -c Debug   # NuGet audit + TreatWarningsAsErrors + security analyzéry
pwsh ./scripts/run-tests.ps1             # build + testy + dependency audit + log
```

## gstack (REQUIRED — global install)

**Before doing ANY work, verify gstack is installed:**

```bash
test -d ~/.claude/skills/gstack/bin && echo "GSTACK_OK" || echo "GSTACK_MISSING"
```

If GSTACK_MISSING: STOP. Do not proceed. Tell the user:

> gstack is required for all AI-assisted work in this repo.
> Install it:
> ```bash
> git clone --depth 1 https://github.com/garrytan/gstack.git ~/.claude/skills/gstack
> cd ~/.claude/skills/gstack && ./setup --team
> ```
> Then restart your AI coding tool.

Do not skip skills, ignore gstack errors, or work around missing gstack.

Using gstack skills: After install, skills like /qa, /ship, /review, /investigate,
and /browse are available. Use /browse for all web browsing.
Use ~/.claude/skills/gstack/... for gstack file paths (the global path).
