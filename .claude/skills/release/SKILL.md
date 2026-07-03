---
name: release
description: Release runbook Kyberware — Git-flow release vetva, bump verzie (SemVer), finalizácia CHANGELOGu, DoD brány a tag do master. Použi pri príprave release-u, bumpe verzie alebo otázke "ako vydať novú verziu".
---

# Release runbook (Git-flow)

Verzia je čisté SemVer (pred-vydania so suffixom `-beta`, `-rc.N`; bez `v` prefixu, žiadny „channel").
Bump verzie sa robí **výhradne v `release/` alebo `hotfix/` vetve**.

## Postup

1. **Východisko:** `git fetch origin` → nová vetva `release/X.Y.Z` z `origin/develop`.
2. **Bump verzie (jediné miesta):**
   - `Directory.Build.props` → `<Version>X.Y.Z</Version>` (jediný zdroj pravdy pre assemblies),
   - `version.json` → `version` + `sourceCommit`/`sourceCommitShort` = plný/krátky SHA aktuálneho HEAD develop.
3. **CHANGELOG:** obsah `[Unreleased]` presuň do nového `## [X.Y.Z] - YYYY-MM-DD`
   (dátum z **git commitov**, nie z „dnes"); `[Unreleased]` nechaj prázdny placeholder;
   doplň porovnávacie linky na konci súboru.
4. **DB `SystemInfo.AppVersion`:** ⚠️ seed v `InitialSchema` migrácii sa smie upravovať **len kým
   migrácia nebola nikde nasadená**. Po prvom produkčnom nasadení sa applied migrácie NIKDY nemenia —
   verzia v DB sa aktualizuje novou migráciou / update mechanizmom.
5. **DoD brány (všetko musí byť zelené):**
   - `pwsh ./scripts/run-tests.ps1` → **`OVERALL: OK`** (build 0/0, dependency audit `Vulnerable: 0`, všetky testy PASS),
   - commit na release vetvu (Conventional Commits, `chore(release): X.Y.Z — ...`),
   - `mkdocs build --strict` → exit 0 (spúšťaj **po commite** — git-revision-date plugin zlyháva na necommitnutých súboroch).
6. **Push** release vetvy; merge robí používateľ:
   - `release/X.Y.Z` → `master` **`--no-ff`** + **tag holým SemVer** (`X.Y.Z`),
   - `release/X.Y.Z` → `develop` (back-merge).
7. **Nikdy:** `git push --force` na `master`/`develop`; commit/push bez pokynu používateľa.

## Kontrola konzistencie verzií

Po bumpe over, že nikde nezostala stará verzia:

```
grep -rn "<stara-verzia>" --include="*.{md,json,props,cs}" .
```

Legitímne výnimky: generické príklady konvencie (README/git-workflow uvádzajú `1.0.0-rc.1` ako vzor suffixu)
a historické záznamy v CHANGELOGu.
