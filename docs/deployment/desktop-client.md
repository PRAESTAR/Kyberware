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

## Vizuál a loading screen

Klient používa **dizajnový jazyk inšpirovaný Claude appkou** (teplý krémový canvas + koralový
akcent + tmavý charcoal v dark režime, serif nadpisy) — prevzatý ako *jazyk*, nie brand identita
(žiadne cudzie logá/wordmark). Tokeny sú CSS premenné v `wwwroot/app.css` (`--kw-canvas`,
`--kw-primary`, …) s automatickým prepínaním light/dark podľa systému; pozadie natívneho okna
(`MainPage`) je zladené.

- **Horná lišta** (`Components/TopStrip.razor`) — ovládanie 1:1 podľa Claude desktop: bočný
  panel · prepínanie zobrazenia · hľadanie · späť/dopredu. V 1.0.0 sú **všetky tlačidlá zámerne
  neaktívne** (funkcie prídu s dashboard UI, návrh `design/financny-dashboard-1.1.html`);
  jediný aktívny prvok shellu je update chip vpravo v lište. Statická kópia lišty je aj
  v pred-boot splashi (`index.html`) — pri zmene uprav **obe** kópie.
- **Natívny `TitleBar`** (`App.xaml.cs`) — pripravená infra; MAUI TitleBar je Windows/Mac
  Catalyst-only a v **unpackaged** builde sa nerenderuje (Windows zobrazuje default caption).
  Aktivuje sa po zabalení klienta (Velopack, ADR-0020).
- **Úvodná obrazovka** — rotujúca drôtená zemeguľa + plniaci sa pruh + nápis **„ČOSKORO"**
  (`Components/LoadingGlobe.razor`, štýly `.kw-splash` a spol. v `app.css`). Nápis je zámerne
  „ČOSKORO", nie „Načítava sa" — shell v 1.0.0 nič nenačítava a obsah (dashboard UI) príde
  ďalšou verziou cez auto-update; nekonečné „načítavanie" by pôsobilo ako zaseknutá appka.
  Rovnaká obrazovka je aj ako **pred-boot splash** v `wwwroot/index.html`, takže prechod na
  Blazor pri štarte je plynulý (bez záblesku). Pri zmene značky/rozloženia/textu treba upraviť
  **obe** kópie (razor komponent aj statický splash v `index.html`).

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

Klient má inštalačný wizard (`/setup`, `Components/Pages/SetupWizard.razor`) s krokmi:

1. **Uvítanie**
2. **Licencia** — zobrazí obsah koreňového [`LICENSE`](https://github.com/PRAESTAR/Kyberware/blob/develop/LICENSE)
   (bundlovaný priamo zo zdroja pravdy, žiadna kópia) — vyžaduje explicitný súhlas.
3. **Adresa API servera** — on-prem adresa zákazníckeho `Kyberware.Api` (nie fixný SaaS endpoint) +
   Entra `authority`/`clientId` pre public client + PKCE.
4. **Dokončenie** — zapíše override do `clientsettings.json` v `FileSystem.AppDataDirectory`
   (mimo balíčka appky, prežije aktualizácie).

Validáciu (bez I/O, plne testovanú) rieši `SetupWizardService.Validate(...)` v `Kyberware.Client`.

!!! note "Stav napojenia v UI"
    Koreň klienta (`Home.razor`) je aktuálne **loading screen** — automatické presmerovanie na
    `/setup` podľa `ClientOptions.IsConfigured` a prihlasovacie/offline obrazovky sa zapoja
    s dashboard UI (finálna verzia, ADR-0019). Wizard stránka aj jeho validácia už existujú
    a sú otestované; plné uplatnenie zmenenej konfigurácie navyše vyžaduje **reštart appky**
    (`ClientOptions` je DI singleton naplnený pri štarte procesu) — vyriešime s inštalačným
    balíkom a "reštartuj teraz" UX.

## Offline read-only cache

Cache-aside per pohľad (ADR-0019 bod 5) — `Kyberware.Client.Offline`:

- `IOfflineCache` — abstrakcia (`TryGetAsync<T>`, `SetAsync<T>`, `PurgeAllAsync`), testovateľná cez
  `InMemoryOfflineCache` fake bez MAUI/LiteDB závislostí.
- `LiteDbOfflineCache` (`Kyberware.Desktop`) — konkrétna implementácia: **LiteDB** (pure-managed,
  funguje aj unpackaged) s AES šifrovaním celého súboru. Heslo je náhodný 32-bajtový kľúč chránený
  **Windows DPAPI** (`DataProtectionScope.CurrentUser`) — alternatíva ku `Kyberware.Security`
  z ADR-0019, keďže tá je zameraná na KEM/podpisy (server-to-server), nie na jednoduché
  at-rest šifrovanie jedného lokálneho súboru pre jedného používateľa.
- **Samoopravné pri poškodení** — ak sa kľúč nedá odšifrovať (poškodený súbor, skopírovaný profil
  z iného stroja) alebo sa cache nedá otvoriť (poškodená, zašifrovaná starým kľúčom), appka
  **nespadne pri štarte**: kľúč sa regeneruje a súbor cache sa zahodí a založí nanovo. Cache sú
  odvodené dáta bez zdroja pravdy (cache-aside), takže cenou je jedno online načítanie navyše.
- `OfflineAwareApplicationInfoProvider` — cache-aside wrapper okolo `IKyberwareApiClient`: skúsi
  živé dáta, pri `HttpRequestException`/timeoute padne na poslednú cachovanú hodnotu s príznakom
  `IsFromCache` + `CachedAtUtc` (pre banner „Offline — dáta z [čas]" v budúcom dashboard UI).
- **Žiadne zápisy offline** — cache je len pre čítanie, presne podľa ADR.
- **Purge** — `IOfflineCache.PurgeAllAsync()` je pripravená pre odhlásenie; UI odhlásenia sa zapojí
  s dashboardom. Server-side deaktivácia používateľa (GDPR, ADR-0011/ADR-0018) purge zatiaľ
  nevynucuje vzdialene — klient cache vyprázdni pri najbližšom vlastnom odhlásení.

Provider aj purge sú implementované a otestované (`Kyberware.UnitTests/Client/`); zobrazenie
(offline banner, tlačidlo odhlásenia) sa zapojí, keď pribudne dashboard UI (aktuálne je koreň
klienta loading screen).

Nový pohľad, ktorý má fungovať offline, si zapojí vlastný `OfflineAwareXyzProvider` podľa
rovnakého vzoru (cache kľúč + `IKyberwareApiClient` volanie + `IOfflineCache`).

## Balenie a auto-update — Velopack (ADR-0020)

Mechanizmus balenia aj auto-update je rozhodnutý: **Velopack**
([ADR-0020](../architecture/decisions/0020-client-auto-update-velopack.md)). UX je zámerne
rovnaké ako v Claude appke:

1. **Ako klient zistí update** — `ClientUpdateService` (`Kyberware.Client.Update`) skontroluje
   update feed hneď pri štarte a potom každé 4 hodiny. Feed je obyčajný priečinok so statickými
   súbormi na internom IIS (URL v `UpdateFeedUrl` v `clientsettings.json`); žiadny cloud.
2. **Tichý download** — nová verzia sa stiahne na pozadí, používateľa nič nevyrušuje.
3. **Chip „Aktualizácia pripravená · Reštartovať"** — až po stiahnutí sa vpravo hore objaví
   koralový chip (`Components/UpdatePill.razor`, štýl `.kw-update-pill` v `app.css`). Klik
   reštartuje appku do novej verzie. **Apply nikdy nebeží automaticky.**
4. **Nútená vetva** (nezávislá od Velopacku) — server so zapnutým `Client:MinSupportedVersion`
   vráti starému klientovi `426 Upgrade Required` (hlavička `X-Client-Version`).

Správanie v špeciálnych stavoch: pri vývoji (`dotnet run`) alebo behu z holej `dotnet publish`
kópie je flow automaticky `Disabled` (appka nebeží z Velopack inštalácie a nemá sa ako sama
vymeniť); prázdny `UpdateFeedUrl` update vypína (testovacie inštalácie); nedostupný feed je
**fail-open** — skúsi sa ďalší tik, appka nikdy nespadne.

### Vydanie novej verzie klienta

Celý delivery proces (tag `klient-X.Y.Z` → CI zostava → GitHub Release → IIS feed → klient)
je automatizovaný a popísaný v [Delivery klienta](client-delivery.md). V skratke: bump
`<Version>` v csproj, tag `klient-X.Y.Z`, po CI spusti na serveri
`scripts/publish-client-feed.ps1`.

!!! warning "Podpisový certifikát"
    Pred širokým rolloutom treba **code-signing certifikát organizácie** (vstup, ktorý musí
    poskytnúť vlastník) — bez podpisu SmartScreen varuje pri prvej inštalácii. Mechanizmus
    updatu funguje aj bez podpisu (interné nasadenie).

## Verziovanie

Klient má **vlastné SemVer** nezávislé od platformy (`Directory.Build.props` override v
`Kyberware.Desktop.csproj`, aktuálne `0.1.0-pre-alpha`) — pozri [ADR-0019 bod 4](../architecture/decisions/0019-desktop-client-architecture.md).
Kompatibilitu s `Kyberware.Api` rieši `/api/v1` kontrakt + `Client:MinSupportedVersion`
(pozri [Referencia → Konfigurácia](../reference/configuration.md)), nie DB register modulov.
