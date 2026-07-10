# Delivery klienta — od tagu po chip „Reštartovať"

Kompletný proces doručovania desktop klienta ([ADR-0020](../architecture/decisions/0020-client-auto-update-velopack.md));
prehľad všetkých pipeline v [CI/CD — automatizácia delivery](ci-cd.md).
Mechanizmus je zámerne rovnaký ako v Claude desktop appke: klient sa **sám dopytuje** na feed,
novú verziu si **ticho stiahne** a používateľovi ukáže len chip „Aktualizácia pripravená ·
Reštartovať".

```mermaid
flowchart LR
    DEV["Vývojár<br/>bump verzie + tag<br/><code>klient-X.Y.Z</code>"]
    CI["GitHub Actions<br/><code>klient-release.yml</code><br/>publish → vpk pack"]
    GH["GitHub Release<br/>Setup.exe + .nupkg<br/>+ releases.win.json"]
    ADMIN["Admin na serveri<br/><code>publish-client-feed.ps1</code>"]
    IIS["Interný IIS<br/>update feed<br/>(statické súbory)"]
    CLIENT["Klient<br/>kontrola pri štarte + à 4 h<br/>tichý download → chip"]

    DEV --> CI --> GH --> ADMIN --> IIS --> CLIENT
```

## Odpovede na tri kľúčové otázky

**Kde sa klient dopytuje na novú verziu?**
Na `UpdateFeedUrl` z jeho `clientsettings.json` — URL interného IIS feedu (napr.
`https://server.firma.local/kyberware-klient/`). Velopack tam číta `releases.win.json`
(zoznam vydaní s verziami a SHA hashmi balíčkov). Kontrola beží pri štarte appky a potom
každé 4 hodiny (`ClientUpdateService`). Žiadny cloud — feed je priečinok statických súborov
na tvojom serveri.

**Podľa čoho sa kompiluje?**
Podľa **git tagu `klient-X.Y.Z`**. Zdroj pravdy verzie je `<Version>` v
`Kyberware.Desktop.csproj` (vlastné SemVer klienta, ADR-0019 bod 4); CI overí, že tag a csproj
sedia — nesúlad je fail. CI skompiluje **presne commit pod tagom** (reprodukovateľné vydanie).

**Podľa čoho sa sťahuje?**
Klient porovná svoju nainštalovanú verziu s najvyššou vo feede. Ak existuje novšia, Velopack
stiahne **delta balíček** (rozdiel oproti aktuálnej verzii — malý) alebo full `.nupkg`
(fallback), integritu overí cez SHA z `releases.win.json`, a rozbalí ju vedľa aktuálnej
verzie. Výmena sa udeje až pri reštarte cez chip.

## Krok za krokom

### 1. Vydanie novej verzie (vývojár)

1. Release vetva klienta z `develop` (Git-flow), bump `<Version>` v `Kyberware.Desktop.csproj`
   — **jediné miesto** verzie klienta.
2. DoD brány (`run-tests.ps1` → `OVERALL: OK`, `mkdocs build --strict`), merge do `master`.
3. Tag na merge commit a push tagu:

    ```powershell
    git tag klient-X.Y.Z
    git push origin klient-X.Y.Z
    ```

### 2. CI zostava (automaticky — `.github/workflows/klient-release.yml`)

Tag `klient-*` spustí workflow, ktorý:

1. overí zhodu verzie tagu s csproj (guard proti tagu na zlom commite),
2. `dotnet publish` klienta (`win-x64`, Release),
3. stiahne predchádzajúce vydanie (`vpk download github`) kvôli **delta balíčku**
   (pri úplne prvom vydaní krok preskočí — vznikne len full),
4. `vpk pack` — vytvorí `Setup.exe`, full + delta `.nupkg` a `releases.win.json`,
5. `vpk upload github` — publikuje **GitHub Release** so všetkými assetmi.

GitHub Release slúži ako **archív vydaní** (a zdroj delta výpočtov pre budúce vydania);
klienti z neho nesťahujú.

### 3. Nasadenie na update feed (admin, na IIS serveri)

```powershell
.\scripts\publish-client-feed.ps1                    # najnovsi klient-* release
.\scripts\publish-client-feed.ps1 -Tag klient-0.2.0  # konkretne vydanie
```

Skript stiahne assety GitHub Release cez `gh` CLI a skopíruje ich do feed priečinka
(default `C:\inetpub\kyberware-klient-feed`). **Staré `.nupkg` vo feede nemaž** — delta
balíčky na ne odkazujú.

### 4. Klient (automaticky)

Pri najbližšej kontrole (štart alebo tik po 4 h) klient uvidí novú verziu, ticho ju stiahne
a zobrazí chip. Klik → reštart do novej verzie. Bez feedu (`UpdateFeedUrl` prázdne) alebo pri
vývojárskom behu je flow vypnutý.

## Jednorazové nastavenie IIS feedu

1. Priečinok `C:\inetpub\kyberware-klient-feed`.
2. V IIS pridaj **aplikáciu/virtuálny adresár** (napr. `/kyberware-klient/`) ukazujúci na
   priečinok — čisto statický obsah, **anonymné čítanie**, HTTPS (interný certifikát stačí).
3. MIME typ pre balíčky (IIS ho defaultne nepozná):

    ```powershell
    # IIS Manager -> MIME Types, alebo:
    & $env:windir\system32\inetsrv\appcmd.exe set config /section:staticContent /+"[fileExtension='.nupkg',mimeType='application/octet-stream']"
    ```

    (`.json` a `.exe` má IIS v defaultnej MIME tabuľke.)

4. Do `clientsettings.json` klientov (wizard/override) nastav
   `"updateFeedUrl": "https://<server>/kyberware-klient/"`.

## Prvá inštalácia u používateľa

Z feedu (alebo GitHub Release) spusti **`Kyberware.Desktop-win-Setup.exe`** — Velopack
inštalátor nainštaluje aktuálnu verziu do používateľského profilu a odtiaľ už funguje
auto-update. (Holé `dotnet publish` kopírovanie ostáva len pre vývoj — taká kópia sa
neaktualizuje, flow je `Disabled`.)

## Rollback

Zlé vydanie: **zmaž jeho súbory z feed priečinka** a vráť `releases.win.json`
z predchádzajúceho vydania (assety má GitHub Release). Klienti, ktorí zlú verziu už majú,
dostanú pri ďalšej kontrole „novú" (staršiu) verziu — Velopack prejde aj na nižšie číslo,
ak je vo feede najvyššie dostupné. Núdzová brzda pre nekompatibilných klientov:
`Client:MinSupportedVersion` na API → `426 Upgrade Required`.

## Podpisovanie (pred širokým rolloutom)

Balíčky zatiaľ **nie sú podpísané** — SmartScreen pri prvej inštalácii varuje. Pred
distribúciou mimo interného okruhu treba code-signing certifikát organizácie (vstup
vlastníka); potom sa do `vpk pack` v CI doplní `--signParams` a certifikát ako GitHub secret.

## Artefakty procesu

| Artefakt | Kde | Účel |
| --- | --- | --- |
| `<Version>` v `Kyberware.Desktop.csproj` | repo | zdroj pravdy verzie klienta |
| tag `klient-X.Y.Z` | git (master) | spúšťač vydania, fixuje commit |
| `.github/workflows/klient-release.yml` | repo | CI zostava + publikácia |
| GitHub Release `klient-X.Y.Z` | GitHub | archív vydaní + zdroj delta |
| `scripts/publish-client-feed.ps1` | repo → server | prenos vydania na feed |
| `C:\inetpub\kyberware-klient-feed` | IIS server | update feed pre klientov |
| `UpdateFeedUrl` v `clientsettings.json` | klientske stroje | kam sa klient dopytuje |
