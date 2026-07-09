# Natívny klient (Kyberware.Desktop) — build, wizard, balenie

Natívny desktop klient nahrádza browser web UI ([ADR-0019](../architecture/decisions/0019-desktop-client-architecture.md)).
Tento dokument popisuje aktuálny stav scaffoldu, lokálny beh a rozhodnutia, ktoré ešte
treba urobiť pred distribúciou koncovým používateľom.

## Projekt

`src/Kyberware.Desktop` — **MAUI Blazor Hybrid**, Windows-first (`net10.0-windows10.0.19041.0`,
`WindowsPackageType=None` — unpackaged). Android/iOS/Mac Catalyst sú zámerne mimo scope tejto
fázy (pridajú sa, keď príde dôraz na mobilnú distribúciu, ADR-0019 bod 8).

- `src/Kyberware.Client` — platformovo neutrálna logika (`net10.0`, žiadne MAUI závislosti):
  HTTP handlery (`ClientVersionHandler`, `TokenAttachingHandler`), `IKyberwareApiClient`,
  `SetupWizardService` validácia. Testovateľné z `Kyberware.UnitTests` bez MAUI workloadu.
- `src/Kyberware.Desktop` — MAUI hostiteľ: `MsalAccessTokenProvider` (MSAL.NET, public client +
  PKCE), `ClientOptionsLoader` (lokálna konfigurácia), Razor stránky (`Home.razor`, `SetupWizard.razor`).

## Vývojárske prostredie

Potrebný **`maui-windows` workload**:

```powershell
dotnet workload install maui-windows
```

Build:

```powershell
dotnet build src/Kyberware.Desktop/Kyberware.Desktop.csproj -c Debug
```

Spustenie (vyžaduje Windows s WebView2 runtime, bežne predinštalovaný na Windows 10/11):

```powershell
dotnet run --project src/Kyberware.Desktop
```

## Prvé spustenie — inštalačný wizard

Klient pri štarte kontroluje lokálnu konfiguráciu (`ClientOptions.IsConfigured`). Pokiaľ nie je
nastavená API adresa a Entra registrácia, presmeruje na `/setup`:

1. **Uvítanie**
2. **Licencia** — zobrazí obsah koreňového [`LICENSE`](https://github.com/PRAESTAR/Kyberware/blob/develop/LICENSE)
   (bundlovaný priamo zo zdroja pravdy, žiadna kópia) — vyžaduje explicitný súhlas.
3. **Adresa API servera** — on-prem adresa zákazníckeho `Kyberware.Api` (nie fixný SaaS endpoint) +
   Entra `authority`/`clientId` pre public client + PKCE.
4. **Dokončenie** — zapíše override do `clientsettings.json` v `FileSystem.AppDataDirectory`
   (mimo balíčka appky, prežije aktualizácie).

Validáciu (bez I/O, plne testovanú) rieši `SetupWizardService.Validate(...)` v `Kyberware.Client`.

!!! note "Obmedzenie aktuálneho scaffoldu"
    Po dokončení wizarda appka urobí `NavigateTo("/", forceLoad: true)` — reštartuje len
    Blazor root, nie MAUI proces. Keďže `ClientOptions` je DI singleton naplnený pri štarte
    procesu, plné uplatnenie novej konfigurácie vyžaduje **reštart appky** (zatiaľ manuálny).
    Vyriešime, keď pribudne inštalačný balík s "reštartuj teraz" UX.

## Offline read-only cache

Cache-aside per pohľad (ADR-0019 bod 5) — `Kyberware.Client.Offline`:

- `IOfflineCache` — abstrakcia (`TryGetAsync<T>`, `SetAsync<T>`, `PurgeAllAsync`), testovateľná cez
  `InMemoryOfflineCache` fake bez MAUI/LiteDB závislostí.
- `LiteDbOfflineCache` (`Kyberware.Desktop`) — konkrétna implementácia: **LiteDB** (pure-managed,
  funguje aj unpackaged) s AES šifrovaním celého súboru. Heslo je náhodný 32-bajtový kľúč chránený
  **Windows DPAPI** (`DataProtectionScope.CurrentUser`) — alternatíva ku `Kyberware.Security`
  z ADR-0019, keďže tá je zameraná na KEM/podpisy (server-to-server), nie na jednoduché
  at-rest šifrovanie jedného lokálneho súboru pre jedného používateľa.
- `OfflineAwareApplicationInfoProvider` — cache-aside wrapper okolo `IKyberwareApiClient`: skúsi
  živé dáta, pri `HttpRequestException`/timeoute padne na poslednú cachovanú hodnotu. UI (`Home.razor`)
  zobrazí banner „Offline — dáta z [čas]", keď výsledok pochádza z cache.
- **Žiadne zápisy offline** — cache je len pre čítanie, presne podľa ADR.
- **Purge** — `IOfflineCache.PurgeAllAsync()` sa volá pri lokálnom odhlásení (`SignOutAsync`
  v `Home.razor`). Server-side deaktivácia používateľa (GDPR, ADR-0011/ADR-0018) purge zatiaľ
  nevynucuje vzdialene — klient cache vyprázdni pri najbližšom vlastnom odhlásení.

Nový pohľad, ktorý má fungovať offline, si zapojí vlastný `OfflineAwareXyzProvider` podľa
rovnakého vzoru (cache kľúč + `IKyberwareApiClient` volanie + `IOfflineCache`).

## Balenie a distribúcia (rozhodnutie čaká na vstup)

ADR-0019 bod 3 počíta s **MSIX + App Installer** alebo **Velopack** ako mechanizmom balenia
*aj* auto-update. Zatiaľ je projekt **unpackaged** (`WindowsPackageType=None`) — vhodné pre
lokálny vývoj a `dotnet publish`, nie pre distribúciu koncovým používateľom. Pred prvým reálnym
rollout-om treba:

1. **Zvoliť mechanizmus** — MSIX (natívna Windows inštalácia + App Installer auto-update) vs.
   Velopack (jednoduchšie CI, funguje aj unpackaged).
2. **Podpisovací certifikát** — MSIX aj Velopack balíky by mali byť podpísané (code-signing
   certifikát organizácie). **Toto je vstup, ktorý musí poskytnúť/schváliť používateľ** —
   nejde o niečo, čo sa dá vygenerovať automaticky.
3. **Hosting update feedu** — kam sa publikujú nové verzie (interný IIS server popri
   `Kyberware.Api`, alebo iný interný súborový server).

Kým tieto rozhodnutia nepadnú, `dotnet publish` zostáva jediný podporovaný spôsob získania
spustiteľného klienta (manuálne skopírovanie na cieľový stroj).

## Verziovanie

Klient má **vlastné SemVer** nezávislé od platformy (`Directory.Build.props` override v
`Kyberware.Desktop.csproj`, aktuálne `0.1.0-pre-alpha`) — pozri [ADR-0019 bod 4](../architecture/decisions/0019-desktop-client-architecture.md).
Kompatibilitu s `Kyberware.Api` rieši `/api/v1` kontrakt + `Client:MinSupportedVersion`
(pozri [Referencia → Konfigurácia](../reference/configuration.md)), nie DB register modulov.
