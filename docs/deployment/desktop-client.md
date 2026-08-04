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

- **Žiadna vlastná navigačná lišta.** Shell 1.0.0 je zámerne holý — jediné chrome je natívny
  `TitleBar`, obsah je úvodná obrazovka. Skoršia horná lišta (`TopStrip` s neaktívnymi
  tlačidlami bočný panel / prepínanie zobrazenia / hľadanie / späť-dopredu) bola **odstránená**:
  ovládanie, ktoré nič nerobí, pôsobí ako rozbitá appka. Navigácia sa vráti spolu s dashboard UI,
  ktoré ju naplní funkciou (návrh `design/financny-dashboard-1.1.html`); pôvodný komponent je
  v git histórii.
- **Natívny `TitleBar`** (`App.xaml.cs`) — značkové logo + wordmark vľavo, pozadie zladené
  s canvasom obsahu. **Renderuje sa aj v unpackaged builde** (overené na `net10.0-windows`,
  MAUI 10.0.20 — staršia poznámka, že sa zobrazí len default Windows caption, už neplatí).
  Jediný aktívny prvok shellu je update chip vpravo hore.
- **Ikona na taskbare — dve nezávislé miesta.** Unpackaged build (`WindowsPackageType=None`)
  nemá MSIX manifest s ikonami, takže Windows si ikonu pre taskbar **nemá odkiaľ vziať** a zobrazí
  zástupnú. Riešia to dve rôzne veci a ľahko sa zamenia:
    - `<ApplicationIcon>` v csproj → ikona **`.exe`** (Prieskumník, Alt+Tab, Správca úloh).
      MAUI ju doplní aj samo z generovaného `appicon.ico`, ten je však single-entry 64×64;
      preto explicitne ukazujeme na značkový 7-veľkostný `assets/branding/kyberware.ico`.
      **Na taskbar to samo nestačí.**
    - `AppWindow.SetTaskbarIcon(...)` v `MauiProgram` (`OnWindowCreated`, Windows App SDK 1.7+)
      → ikona **taskbaru**. MAUI si v konštruktore okna ťahá len 32×32 z `.exe` a taskbar
      nenastavuje. Preto sa `.ico` kopíruje vedľa `.exe` (`CopyToOutputDirectory` +
      `CopyToPublishDirectory` — Velopack balí publish výstup).
- **Písmo — [Noto Sans](https://fonts.google.com/noto/specimen/Noto+Sans)** (SIL OFL) v celom UI.
  Variabilný TTF je **zabalený v appke** (`assets/fonts/NotoSans.ttf`, jeden fyzický súbor
  linkovaný aj ako `MauiFont` pre natívnu vrstvu, aj do `wwwroot/fonts/` pre WebView) —
  **nie z Google CDN**: klient je on-prem a offline-first (ADR-0019 bod 5), externé volanie by ho
  v odstrihnutej sieti rozbilo. OFL vyžaduje, aby text licencie sprevádzal font → `assets/fonts/OFL.txt`.
- **CJK, arabčina a dévanágarí — subsetované fonty.** Základné Noto Sans nesie latinku, gréčtinu
  a cyriliku; čínske, japonské, arabské a hindské znaky v popiske by inak spadli na systémové
  písmo. Namiesto celých rodín (Noto Sans SC ~17 MB, JP ~9 MB, Arabic ~0,8 MB, Devanagari ~0,6 MB)
  sú v `assets/fonts/` **subsety len s použitými znakmi** — spolu **~28 KB**. Majú rovnaký názov rodiny a líšia sa `unicode-range`,
  takže výber súboru rieši prehliadač a `font-family` sa nikde nemení. **Po zmene textov popisky
  ich treba pregenerovať** (vyžaduje `pip install fonttools brotli`):

    ```powershell
    # zdrojove fonty: https://github.com/google/fonts/tree/main/ofl/{notosanssc,notosansjp,notosansarabic}
    python -m fontTools.subset notosanssc.ttf     --text="即将推出" --flavor=woff2 --layout-features='*' --no-hinting --output-file=assets/fonts/NotoSansSC-subset.woff2
    python -m fontTools.subset notosansjp.ttf     --text="近日公開" --flavor=woff2 --layout-features='*' --no-hinting --output-file=assets/fonts/NotoSansJP-subset.woff2
    python -m fontTools.subset notosansarabic.ttf --text="قريبًا"   --flavor=woff2 --layout-features='*' --no-hinting --output-file=assets/fonts/NotoSansArabic-subset.woff2
    python -m fontTools.subset notosansdevanagari.ttf --text="जल्द आ रहा है" --flavor=woff2 --layout-features='*' --no-hinting --output-file=assets/fonts/NotoSansDevanagari-subset.woff2
    ```

    `--layout-features='*'` je pri arabčine a dévanágarí **povinné** — bez zachovaných GSUB/GPOS
    tabuliek by sa znaky vykreslili samostatne, bez ligatúr a spojok.

    Nezabudni zosúladiť `unicode-range` v `app.css` s novými znakmi — inak sa font pre ne nepoužije.
- **Zemeguľa** — `<canvas>` s **textúrovanou rotujúcou guľou**
  ([`wwwroot/js/globe.js`](https://github.com/PRAESTAR/Kyberware/blob/develop/src/Kyberware.Desktop/wwwroot/js/globe.js)):
  machovo zelené pevniny s piesočnými oblasťami pri obratníkoch, oceán so zvírenou hladinou,
  svetlý lem pobrežia a vrhnutý tieň pod pevninou (efekt vyrezanej vrstvy), polárne čiapky
  a Lambertovo tieňovanie so svetlom zľava zhora. Pohľad je naklonený 18°, otáčka trvá 18 s.

    Ako to funguje: z pobreží sa **raz** vygeneruje equirectangular textúra — povrch je
    **procedurálny** (fraktálny šum, žiadny bitmapový asset), takže vlákna, piesočné pásma
    aj víry na hladine vznikajú výpočtom. Potom sa pre každý pixel disku **inverznou
    ortografickou projekciou** zistí, ktoré miesto gule tam leží, a odtiaľ sa vzorkuje textúra.
    Zemepisná šírka aj tieňovanie sú na pixel konštantné — otáčaním sa mení len zemepisná dĺžka —
    takže sa **predpočítajú do polí** a v každom snímku už ide len vyhľadanie v textúre. Vďaka
    tomu beží plynulo bez WebGL; generovanie textúry stojí ~70 ms raz pri štarte.

    !!! note "Šum musí byť periodický"
        Textúra sa na guli ovíja dokola, takže šum je periodický v osi x — inak by na 180.
        poludníku vznikol viditeľný šev.

    !!! note "Prečo sa hotový obrázok gule nedá otáčať"
        Render gule (napr. PNG zo stocku) obsahuje len **privrátenú polovicu** — pri otočení by
        nebolo čo zobraziť, 2D rotácia by pôsobila ako koleso. Preto sa guľa skladá tu a textúra
        je odvodená z reálnych pobreží.

    !!! note "Prečo JavaScript, keď zvyšok splashu je čisté CSS"
        Guľa je výpočet (projekcia a tieňovanie na pixel), nie štýl. Skript je načítaný **raz**
        v `index.html` a cez `MutationObserver` obsluhuje aj pred-boot splash, aj Blazor komponent,
        takže markup ostáva v oboch rovnaký (`<canvas class="kw-globe">`) a logika je na jednom
        mieste. Pri `prefers-reduced-motion` vykreslí statický záber.

    Súradnice pobreží (`wwwroot/js/world-coastlines.js`, ~28 kB) sú generované z **Natural Earth
    110m land** (public domain) skriptom
    [`scripts/generate-world-map.py`](https://github.com/PRAESTAR/Kyberware/blob/develop/scripts/generate-world-map.py):
    malé ostrovy zahadzuje, body zjednodušuje (Ramer–Douglas–Peucker) a dlhé úseky naopak
    **zahusťuje** — na guli sa musia ohýbať, inak by sa premietli ako rovná tetiva a pobrežie by
    guľu „presekalo".
- **Úvodná obrazovka je vždy tmavá**, nezávisle od systémovej témy (`--kw-splash-bg`) — zemeguľa
  aj biela popiska (`--kw-splash-ink`) sú navrhnuté na tmavé pozadie a na krémovom canvase by
  biely text zmizol. Zvyšok appky tému naďalej rešpektuje. Plniaci sa pruh je **červený**
  (`--kw-loader`), nie koralový ako zvyšok UI.
- **Úvodná obrazovka** — rotujúca zemeguľa + plniaci sa pruh + nápis **„Už čoskoro"**
  (`Components/LoadingGlobe.razor`, štýly `.kw-splash` a spol. v `app.css`). Nápis je zámerne
  „Už čoskoro", nie „Načítava sa" — shell v 1.0.0 nič nenačítava a obsah (dashboard UI) príde
  ďalšou verziou cez auto-update; nekonečné „načítavanie" by pôsobilo ako zaseknutá appka.
  Popiska **rotuje 9 svetovými jazykmi po 3 s** (sk → en → zh-Hans → ja → de → es → pt → ar → hi,
  celý cyklus 27 s), synchronizovane s jedným cyklom plniaceho sa pruhu, a zobrazuje sa
  **verzálkami** (`text-transform`, nie natvrdo v texte). Text sa **vymieňa skokom, bez
  prelínania** — animácia beží so `step-end`, takže `opacity` neinterpoluje a jazyk sa preklopí
  presne vo chvíli, keď sa dokončí plniaci sa pruh. Rotácia je **čisté CSS** (`.kw-caption`,
  `@keyframes kw-caption-cycle`) — bez JS, takže identický blok funguje v Blazor komponente aj
  v pred-boot splashi. Arabčina má navyše `dir="rtl"`; arabčine aj hindčine je vypnutý
  `letter-spacing` — sú to spájané písma (arabčina ligatúrami, dévanágarí horným ťahom
  *širorékha*) a rozpal medzi znakmi by ich rozlomil.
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
`Kyberware.Desktop.csproj`, aktuálne `1.0.0`) — pozri [ADR-0019 bod 4](../architecture/decisions/0019-desktop-client-architecture.md).
Prvé spoločné vydanie **štartuje na rovnakom čísle ako jadro** (ADR to výslovne pripúšťa);
nezávislosť tým nezaniká — ďalšie verzie klienta sa od platformy môžu rozísť (patch jadra
nevynucuje redistribúciu klienta a naopak).
Kompatibilitu s `Kyberware.Api` rieši `/api/v1` kontrakt + `Client:MinSupportedVersion`
(pozri [Referencia → Konfigurácia](../reference/configuration.md)), nie DB register modulov.
