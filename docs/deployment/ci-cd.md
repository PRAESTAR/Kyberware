# CI/CD — automatizácia delivery

Prehľad **celej automatizácie** od commitu po doručenie: čo beží samo (GitHub Actions), čo je
zámerne manuálne (on-prem doktrína, [ADR-0005](../architecture/decisions/0005-iis-windows-server-2019.md))
a presné návody na každý delivery tok.

```mermaid
flowchart TB
    subgraph GIT["Git udalosti"]
        PR["push / PR<br/>master · develop"]
        TAGP["tag <code>X.Y.Z</code><br/>(platforma)"]
        TAGK["tag <code>klient-X.Y.Z</code><br/>(desktop klient)"]
    end

    subgraph CI["GitHub Actions"]
        BUILD["<b>build.yml</b><br/>build + testy + audit"]
        DOCS["<b>docs.yml</b><br/>mkdocs --strict + artifact"]
        KLIENT["<b>klient-release.yml</b><br/>publish → vpk pack → Release"]
    end

    subgraph SRV["Interný server (manuálne kroky admina)"]
        API["IIS — Kyberware.Api<br/>(dotnet publish + kopírovanie)"]
        FEED["IIS — update feed klienta<br/>(publish-client-feed.ps1)"]
        DOCSRV["interný hosting docs<br/>(artifact zo CI)"]
    end

    PR --> BUILD
    PR --> DOCS
    TAGK --> KLIENT
    TAGP -. "release platformy<br/>(runbook, bez CI deployu)" .-> API
    KLIENT --> FEED
    DOCS -. "site artifact" .-> DOCSRV
```

## Mapa workflowov

| Workflow | Trigger | Runner | Čo robí | Brány (fail = červené CI) |
| --- | --- | --- | --- | --- |
| [`build.yml`](https://github.com/PRAESTAR/Kyberware/blob/develop/.github/workflows/build.yml) | push/PR na `master`/`develop` (mimo čisto-docs zmien), manuálne | `windows-2022` | MAUI workload → `dotnet build -c Release` → `dotnet test` nad celým `Kyberware.slnx` | `TreatWarningsAsErrors`, NuGet audit, security analyzéry, všetky testy |
| [`docs.yml`](https://github.com/PRAESTAR/Kyberware/blob/develop/.github/workflows/docs.yml) | push/PR dotýkajúce sa `docs/**`, `mkdocs.yml`, `requirements-docs.txt`; manuálne | `ubuntu-latest` | `mkdocs build --strict` + upload `site` artefaktu (14 dní) | akýkoľvek mkdocs warning (strict) |
| [`klient-release.yml`](https://github.com/PRAESTAR/Kyberware/blob/develop/.github/workflows/klient-release.yml) | push tagu `klient-*` | `windows-2022` | kontrola zhody verzie tagu ↔ csproj → `dotnet publish` win-x64 → `vpk download` (delta) → `vpk pack` → GitHub Release | nesúlad verzií, build/publish chyba |

**Lokálne zrkadlo CI:** `pwsh ./scripts/run-tests.ps1` robí to isté čo `build.yml`
(build 0/0 + testy + dependency audit + log) a `python -m mkdocs build --strict` to isté čo
`docs.yml` — čo prejde lokálne, prejde aj v CI.

## Delivery toky — návody

### 1. Platforma (`Kyberware.Api` na IIS)

Release riadi **Git-flow runbook** (`.claude/skills/release/SKILL.md`,
[git-workflow](../development/git-workflow.md)):

1. `release/X.Y.Z` z develop → bump `Directory.Build.props` + `version.json` → CHANGELOG →
   DoD brány → merge `--no-ff` do `master` + **tag holým SemVer** (`X.Y.Z`).
2. Tag platformy CI deploy **nespúšťa** — nasadenie na interný IIS je manuálny krok admina:
   `dotnet publish` podľa [Publish](publish.md) a kopírovanie podľa [IIS runbooku](iis.md).

Prečo bez CI deployu: GitHub runner nemá (a nemá mať) sieťový prístup na interný server.
Automatizovať sa dá **self-hosted runnerom** na serveri — vedomé budúce rozšírenie, viď
[Čo je zámerne manuálne](#co-je-zamerne-manualne-a-buduce-rozsirenia).

### 2. Desktop klient (auto-update feed)

Jediný plne automatizovaný delivery tok (detailne [Delivery klienta](client-delivery.md)):

```powershell
# 1) bump <Version> v src/Kyberware.Desktop/Kyberware.Desktop.csproj (release vetva, merge do master)
# 2) tag na merge commit:
git tag klient-X.Y.Z
git push origin klient-X.Y.Z
# 3) pockaj na zelene klient-release CI (GitHub Release vznikne automaticky)
# 4) na IIS serveri:
.\scripts\publish-client-feed.ps1
```

Klienti si novú verziu stiahnu sami (kontrola pri štarte + každé 4 h) a ukážu chip
„Aktualizácia pripravená · Reštartovať".

### 3. Dokumentácia

`docs.yml` dokumentáciu **validuje** (`--strict`) a odkladá hotový `site/` ako CI artifact
(GitHub Pages je pre privátne org repo premium feature). Interné publikovanie: stiahni
artifact `kyberware-docs-<sha>` z behu na `master` a rozbaľ na interný web server — alebo
lokálne `python -m mkdocs build` a skopíruj `site/`.

## Secrets a oprávnenia

| Čo | Kde | Použitie |
| --- | --- | --- |
| `GITHUB_TOKEN` (automatický) | všetky workflowy | `build`/`docs` len `contents: read`; `klient-release` má `contents: write` (vytvára GitHub Release) |
| code-signing certifikát | **zatiaľ nie je** | pred širokým rolloutom klienta sa pridá ako repo secret + `--signParams` do `vpk pack` ([ADR-0020](../architecture/decisions/0020-client-auto-update-velopack.md)) |

Žiadne ďalšie secrets — deploy na interný server sa nerobí z CI, takže v GitHube nie sú
žiadne prístupy do internej siete (menšia útočná plocha).

## Troubleshooting CI

| Symptóm | Príčina | Riešenie |
| --- | --- | --- |
| `NETSDK1112` (runtime pack ... not downloaded) v build/klient-release | samostatný `dotnet restore` + `--no-restore` — MAUI Windows dostáva `RuntimeIdentifier` až v build targets | nechaj build/publish urobiť implicitný restore (tak sú workflowy napísané — nepridávaj samostatný restore) |
| `setup-python` padá na pip cache | pip cache vyžaduje explicitnú cestu k requirements | `cache-dependency-path: requirements-docs.txt` (už nastavené) |
| `klient-release` padá hneď na začiatku | tag `klient-X.Y.Z` nesedí s `<Version>` v `Kyberware.Desktop.csproj` | tag zmaž, bumpni csproj (release vetva), tagni znova správny commit |
| krok „Stiahni predchádzajúce vydanie" červený pri **prvom** vydaní klienta | ešte neexistuje žiadny `klient-*` release, delta sa nemá z čoho počítať | v poriadku (krok je `continue-on-error`) — vznikne len full balíček |
| `docs.yml` padá na git-revision-date | necommitnuté/nové súbory bez git histórie | plugin potrebuje commitnuté súbory; lokálne spúšťaj `--strict` až po commite |
| MAUI workload krok trvá dlho | workload sa inštaluje pri každom behu | známe; runner cache workloadov zatiaľ nezavádzame (beh ~5 min je prijateľný) |

## Čo je zámerne manuálne a budúce rozšírenia {: #co-je-zamerne-manualne-a-buduce-rozsirenia }

| Krok | Prečo manuálne | Budúca automatizácia |
| --- | --- | --- |
| Deploy `Kyberware.Api` na IIS | GitHub runner nemá prístup do internej siete (zámerne) | self-hosted runner na serveri + deploy job (rozhodnutie si vyžiada ADR) |
| Prenos vydania klienta na feed | to isté — feed je na internom IIS | ten istý self-hosted runner môže spúšťať `publish-client-feed.ps1` |
| Publikovanie docs na interný web | GitHub Pages nedostupné pre privátne org repo | artifact → interný web server; prípadne self-hosted runner |
| Tag release-u (platforma aj klient) | human-in-the-loop — vydanie je rozhodnutie vlastníka | zostáva manuálne zámerne |
| Podpisovanie balíčkov klienta | čaká na code-signing certifikát organizácie | secret + `--signParams` v `klient-release.yml` |
