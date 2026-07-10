# ADR-0020: Auto-update desktop klienta cez Velopack

* **Status:** prijaté
* **Dátum:** 2026-07-10
* **Autor:** MAGØRS, organisation.

## Kontext

[ADR-0019 bod 3](0019-desktop-client-architecture.md) nechal mechanizmus balenia a auto-update
klienta otvorený (MSIX + App Installer vs. Velopack). Zároveň padla požiadavka na presné UX
aktualizácie: **rovnaké ako Claude desktop appka** — aktualizácia sa stiahne ticho na pozadí,
používateľa nič nevyrušuje a až keď je pripravená, objaví sa nenápadný chip
„Aktualizácia pripravená · Reštartovať"; klik reštartuje appku do novej verzie.

Nútená vetva už existuje nezávisle: klient posiela `X-Client-Version` a server so zapnutým
`Client:MinSupportedVersion` vráti starému klientovi **426 Upgrade Required**
([ADR-0016](0016-api-versioning-mobile.md)).

## Rozhodnutie

**Velopack** (nástupca Squirrel.Windows — rovnaká rodina, akú používa Electron svet vrátane
Claude appky), nie MSIX:

- **In-app UX je splniteľné len s Velopackom** — kontrola feedu, tichý download aj „apply pri
  reštarte" sú API volania v našej réžii, takže chip vieme vykresliť presne podľa predlohy.
  MSIX/App Installer robí update na úrovni OS (mimo našej grafiky, vlastné dialógy Windows).
- **Funguje unpackaged** (`WindowsPackageType=None` ostáva) a nevyžaduje Store/App Installer
  infraštruktúru — sedí s doktrínou standalone Windows Server + IIS ([ADR-0005](0005-iis-windows-server-2019.md)):
  update feed je obyčajný **priečinok na internom IIS** vedľa `Kyberware.Api` (statické súbory),
  žiadny cloud.
- Delta balíčky a rollback dostávame zadarmo.

### Architektúra v kóde

- **`Kyberware.Client.Update`** (platformovo neutrálne, plne testované): `IClientUpdateSource`
  (abstrakcia zdroja), `ClientUpdateService` (stavový flow `Disabled/Idle/Checking/Downloading/Ready`,
  periodická kontrola každé 4 h + hneď pri štarte, **fail-open** pri nedostupnom feede),
  `ClientUpdateState`.
- **`Kyberware.Desktop.Update.VelopackUpdateSource`** — adaptér na `Velopack.UpdateManager`;
  `VelopackApp.Build().Run()` beží ako prvé v `MauiProgram` (install/uninstall/update hooky).
- **`Components/UpdatePill.razor`** + `.kw-update-pill` v `app.css` — chip vpravo hore, zobrazí
  sa len v stave `Ready`; klik → `ApplyAndRestart()`.
- **Konfigurácia:** `UpdateFeedUrl` v `clientsettings.json` (voliteľné). Prázdne = update vypnutý
  (testovacie inštalácie); pri behu mimo Velopack inštalácie (vývoj, holé `dotnet publish`) je
  flow `Disabled` automaticky — appka sa nemá ako sama vymeniť.

### Zásady

- **Apply nikdy nebeží automaticky** — výhradne kliknutím používateľa na chip (žiadne modálne
  okná, žiadny reštart bez súhlasu). Jediná výnimka je nútený upgrade cez 426, ktorý rieši server.
- **Fail-open** — nedostupný feed/offline klient nikdy nezhodí appku; skúsi sa ďalší tik.

## Dôsledky

- Release proces klienta získava krok `vpk pack` (z `dotnet publish` outputu) a kopírovanie
  vydania do feed priečinka na IIS — doplní sa do `/release` runbooku pri prvom balenom vydaní.
- **Podpisový certifikát organizácie** (code-signing) je pred širokým rolloutom nutný vstup
  vlastníka — bez neho SmartScreen varuje pri prvej inštalácii; mechanizmus updatu funguje aj bez
  podpisu (interné nasadenie).
- MSIX zostáva možnou budúcou alternatívou pre distribúciu cez firemný katalóg; toto ADR rieši
  interný rollout a Claude-style UX.
