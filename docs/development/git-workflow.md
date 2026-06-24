# Git workflow — Git-flow

Projekt používa **Git-flow**: dve trvalé vetvy (`master`, `develop`) a tri typy
podporných vetiev (`feature/`, `release/`, `hotfix/`). Verzia tagov je **bez prefixu**
(holé SemVer, napr. `1.0.0`).

## Vetvy

| Vetva | Typ | Z čoho | Kam sa merguje | Účel |
| --- | --- | --- | --- | --- |
| `master` | trvalá | — | — | **Produkčná**. Každý commit je release, otagovaný. Žiadna priama práca. |
| `develop` | trvalá | — | — | **Integračná**. Sem sa zlievajú features; tu sa skladá ďalší release. |
| `feature/<nazov>` | podporná | `develop` | `develop` | Nová funkcionalita / modul. Napr. `feature/integration-sap`. |
| `release/<verzia>` | podporná | `develop` | `master` **a** `develop` | Príprava release-u (bump verzie, docs, posledné bugfixy). Napr. `release/1.1.0`. |
| `hotfix/<verzia>` | podporná | `master` | `master` **a** `develop` | Urgentná oprava produkcie. Napr. `hotfix/1.0.1`. |

> Prefixy (`feature/`, `release/`, `hotfix/`) a vetvy `master`/`develop` sú zhodné
> s nastavením v Git-flow inicializácii. Version tag prefix je prázdny → tagy sú `1.0.0`.

## Diagram

```mermaid
%%{init: {'gitGraph': {'mainBranchName': 'master'}}}%%
gitGraph
    commit id: "1.0.0" tag: "1.0.0"
    branch develop
    checkout develop
    commit id: "develop base"
    branch feature/integration-sap
    checkout feature/integration-sap
    commit id: "feat: SAP klient"
    commit id: "test: SAP"
    checkout develop
    merge feature/integration-sap
    branch release/1.1.0
    checkout release/1.1.0
    commit id: "chore: bump 1.1.0"
    checkout master
    merge release/1.1.0 tag: "1.1.0"
    checkout develop
    merge release/1.1.0
```

## Feature workflow

```powershell
git checkout develop
git pull
git checkout -b feature/integration-sap
# commit-uj často (conventional commits), spusti pwsh ./scripts/run-tests.ps1
git push -u origin feature/integration-sap
# Pull request do develop, review, squash/rebase & merge
```

1. **Vždy** vetvíš z aktuálneho `develop`.
2. Pred PR: **`pwsh ./scripts/run-tests.ps1` musí skončiť `OVERALL: OK`** (Definition of Done).
3. PR **do `develop`** (nie do `master`), review aspoň 1 člena, squash/rebase & merge.
4. **Verziu nebumpuj** vo feature vetve — to sa robí až v `release/`.

## Release workflow

Keď je `develop` pripravený na vydanie:

```powershell
git checkout develop && git pull
git checkout -b release/1.1.0
# 1) bump verzie: version.json + Directory.Build.props (<Version>)
# 2) docs/CHANGELOG, posledné stabilizačné bugfixy
# 3) pwsh ./scripts/run-tests.ps1  -> OVERALL: OK
# merge do master + tag, a späť do develop
git checkout master && git merge --no-ff release/1.1.0
git tag -a 1.1.0 -m "Release 1.1.0"
git checkout develop && git merge --no-ff release/1.1.0
git push origin master develop 1.1.0
git branch -d release/1.1.0
```

- Na `release/` vetve sa robí **jediný oficiálny bump verzie** (inde sa verzia nemení).
- Merge do `master` je vždy **`--no-ff`** (zachová release point).

## Hotfix workflow

Kritická chyba v produkcii (`master`):

```powershell
git checkout master && git pull
git checkout -b hotfix/1.0.1
# fix + test + bump patch verzie (version.json + Directory.Build.props)
# pwsh ./scripts/run-tests.ps1  -> OVERALL: OK
git checkout master && git merge --no-ff hotfix/1.0.1
git tag -a 1.0.1 -m "Hotfix 1.0.1"
git checkout develop && git merge --no-ff hotfix/1.0.1
git push origin master develop 1.0.1
git branch -d hotfix/1.0.1
```

Hotfix sa merguje do **`master` aj `develop`**, aby sa oprava nestratila.

## Tagovanie release-ov

- Tag vzniká pri merge do `master` (release alebo hotfix).
- Formát: **holé SemVer bez prefixu** — stabilné `1.0.0`, `1.1.0`, `1.0.1`; **pred-vydania
  so SemVer suffixom** `1.0.0-pre-alpha`, `1.0.0-beta`, `1.0.0-rc.1` (version tag prefix je prázdny).
- **Žiadne samostatné pole „channel"** — pred-vydanie je súčasť verzie (suffix).
- Aktuálne sme `1.0.0-pre-alpha` (viď `version.json`).

## Conventional commits

| Prefix | Pre čo |
| --- | --- |
| `feat:` | Nová funkcionalita |
| `fix:` | Oprava bugu |
| `chore:` | Závislosti, build, údržba |
| `docs:` | Dokumentácia |
| `test:` | Pridanie alebo zmena testov |
| `refactor:` | Reštrukturalizácia bez zmeny správania |
| `perf:` | Vylepšenie výkonu |
| `style:` | Formátovanie, žiadne zmeny logiky |
| `build:` | Build systém, CI |

Na konci commitu `Co-Authored-By` riadok. Príklad:

```
feat: implementovať CreateIntegrationCommand handler

Pridáva command + handler + validator + Mapster konfiguráciu.

Refs: #42
```

## Pravidlá pre PR

- [ ] `pwsh ./scripts/run-tests.ps1` → **`OVERALL: OK`** (build 0/0, dependency audit čistý, testy zelené).
- [ ] PR opisuje **čo**, **prečo** a **ako otestovať**.
- [ ] Žiadne credential-y v diff-e.
- [ ] Dokumentácia v `docs/` (a `mkdocs.yml` nav) aktualizovaná, ak treba; veľké rozhodnutie → ADR.
- [ ] Verzia bumpnutá **iba** v `release/` alebo `hotfix/` vetve.

## Rebase vs merge

- **Feature vetvy** — `git rebase develop` pred PR (čistá história).
- **`release/`/`hotfix/` → `master`** — vždy **`--no-ff`** merge (release point).
- **Nikdy `git push --force`** na zdieľané vetvy (`master`, `develop`).
