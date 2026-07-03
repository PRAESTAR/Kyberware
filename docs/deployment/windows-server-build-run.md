# Kompilácia a spustenie na Windows Serveri (od nuly)

Tento návod je **samostatný** a **kompletný** — prevedie ťa od čistého Windows Servera
až po bežiacu aplikáciu Kyberware. Nepredpokladá žiadne predinštalované nástroje,
CI pipeline ani znalosť projektu. Všetky príkazy sú v **PowerShell** (spúšťaj ako
**Administrator**, ak nie je uvedené inak).

!!! info "Pre koho je tento návod"
    Pre nasadenie/otestovanie priamo na serveri, kde **kompiluješ zo zdrojákov**.
    Ak už máš hotové `publish/` artefakty z iného stroja, môžeš preskočiť na
    [krok 5](#krok-5-spustenie) alebo rovno na [IIS runbook](iis.md).

---

## Prehľad — čo budeme robiť

1. Nainštalujeme **.NET 10 SDK** (obsahuje aj runtime aj nástroje na kompiláciu).
2. Získame **zdrojový kód** (git clone alebo skopírovanie).
3. **Skompilujeme** projekt (`dotnet build`).
4. Nastavíme **konfiguráciu** (connection stringy, prostredie).
5. **Spustíme** — najprv rýchlo cez Kestrel (na overenie), potom voliteľne cez IIS (produkcia).
6. **Overíme**, že beží.

Kyberware sa skladá z dvoch samostatne spustiteľných častí:

| Časť | Čo robí | Default HTTP port (dev) |
| --- | --- | --- |
| **`Kyberware.Web`** | Hostí Blazor WASM SPA (admin UI) + admin API | `5157` |
| **`Kyberware.Api`** | REST API pre externé integrácie | `5084` |

Pre základné otestovanie stačí spustiť **`Kyberware.Web`** — to je hlavné používateľské rozhranie.

---

## Predpoklady

| Položka | Detail |
| --- | --- |
| OS | Windows Server 2019 / 2022 / 2025 (x64) |
| .NET SDK | **10.0** (pin v `global.json` je `10.0.203`, stačí najnovšie 10.0.2xx) |
| Git | voliteľné (na `git clone`); alebo zdrojáky skopíruj ručne |
| MS SQL Server | **voliteľné pre prvé spustenie** — viď [krok 4](#krok-4-konfiguracia) |
| MongoDB | **voliteľné pre prvé spustenie** |
| Práva | lokálny administrátor (na inštalácie a firewall) |

!!! tip "Databázy nie sú nutné na to, aby aplikácia naštartovala"
    Pripojenie na MS SQL aj MongoDB je **lazy** (nadviaže sa až pri prvom dotaze).
    Aplikácia teda **naštartuje aj bez bežiacich databáz** — len funkcie, ktoré dáta
    reálne potrebujú, vrátia chybu, kým databázy nepripojíš. Na overenie „beží to"
    žiadnu databázu nepotrebuješ.

---

## Krok 1 — Inštalácia .NET 10 SDK

Potrebuješ **SDK** (nie len runtime / hosting bundle), pretože budeme na serveri **kompilovať**.

### Možnosť A — oficiálny inštalátor (funguje všade)

1. Na serveri otvor v prehliadači: <https://dotnet.microsoft.com/download/dotnet/10.0>
2. Stiahni **SDK x64** inštalátor (`dotnet-sdk-10.0.xxx-win-x64.exe`).
3. Spusti ho a preklikaj inštaláciu (alebo ticho cez príkaz nižšie).

```powershell
# tichá inštalácia stiahnutého inštalátora (uprav názov súboru podľa stiahnutého)
Start-Process -FilePath "$HOME\Downloads\dotnet-sdk-10.0.203-win-x64.exe" `
    -ArgumentList "/install","/quiet","/norestart" -Wait
```

### Možnosť B — cez winget (Windows Server 2022/2025)

```powershell
winget install Microsoft.DotNet.SDK.10 --silent --accept-source-agreements
```

### Overenie inštalácie

Otvor **nové** PowerShell okno (aby sa načítal aktualizovaný `PATH`) a spusti:

```powershell
dotnet --version
dotnet --list-sdks
```

Musíš vidieť verziu **10.0.2xx** (napr. `10.0.203`). Ak `dotnet` nie je rozpoznané,
reštartuj okno alebo server, prípadne pridaj `C:\Program Files\dotnet\` do `PATH`.

---

## Krok 2 — Získanie zdrojového kódu

### Možnosť A — Git clone (odporúčané)

Ak nemáš Git, nainštaluj ho:

```powershell
winget install Git.Git --silent      # alebo stiahni z https://git-scm.com/download/win
```

Naklonuj repozitár (privátny — pri výzve zadaj GitHub login / Personal Access Token):

```powershell
cd C:\
git clone https://github.com/PRAESTAR/Kyberware.git
cd C:\Kyberware
git checkout develop      # alebo master / konkrétny tag, napr. 1.0.0
```

### Možnosť B — Bez Gitu (skopírovanie)

Na GitHube → tlačidlo **Code → Download ZIP**, prenes na server, rozbaľ napr. do `C:\Kyberware`.
(ZIP neobsahuje git históriu, na kompiláciu to ale netreba.)

Po tomto kroku predpokladáme koreň repozitára v **`C:\Kyberware`**.

---

## Krok 3 — Kompilácia

```powershell
cd C:\Kyberware

# 1) stiahnutie NuGet balíčkov
dotnet restore Kyberware.slnx

# 2) kompilácia celého solution (Release)
dotnet build Kyberware.slnx -c Release --no-restore
```

Očakávaný výsledok: **`Build succeeded. 0 Error(s)`**.

Voliteľne over, že prejdú testy:

```powershell
dotnet test Kyberware.slnx -c Release --no-build
```

!!! warning "Ak build hlási nezhodu SDK verzie"
    `global.json` vyžaduje SDK z radu `10.0.2xx`. Ak máš novší/iný rad a build padne na
    verzii, buď doinštaluj zodpovedajúce SDK (krok 1), alebo uprav `global.json`
    (`rollForward: latestMajor` dočasne uvoľní obmedzenie).

---

## Krok 4 — Konfigurácia {#krok-4-konfiguracia}

Celá konfigurácia je v **jednom centrálnom súbore `config/kyberware.json`** (zdieľanom
oboma hostiteľmi). Pre produkčné hodnoty vytvor vedľa neho **`config/kyberware.Production.json`**
(prepisuje len uvedené kľúče). Plná referencia: [Referencia → Konfigurácia](../reference/configuration.md).

Hlavné kľúče (`config/kyberware.json`):

```json
{
  "Application": { "Name": "Kyberware" },
  "Database": {
    "SqlServer": { "ConnectionString": "Server=.;Database=Kyberware;Trusted_Connection=True;TrustServerCertificate=True;Encrypt=True" },
    "Mongo": { "ConnectionString": "mongodb://localhost:27017", "Database": "Kyberware" }
  },
  "Authentication": { "Enabled": false }
}
```

- **`Database:SqlServer:ConnectionString`** — uprav `Server=` na tvoj SQL inštanciu (napr. `Server=SQL01\\PROD`).
  Connection string **musí existovať**, inak sa aplikácia pri štarte nespustí (validuje sa
  hneď) — default `Server=.` ukazuje na lokálnu default inštanciu.
- **`Database:Mongo:ConnectionString`** — adresa MongoDB.
- **`Authentication:Enabled`** — ponechaj `false`; SSO (Microsoft Entra) je zatiaľ vypnuté,
  takže aplikácia beží anonymne. Nezapínaj bez doplnenej Entra konfigurácie
  (viď [SSO návod](../development/sso-microsoft-entra.md)).

!!! note "Citlivé hodnoty"
    Heslá a reálne connection stringy daj do **environment variables** alebo do
    **`config/kyberware.Local.json`** (gitom ignorované). Override cez ENV premennú:
    `Database__SqlServer__ConnectionString=...` (nested kľúče oddeľuje `__`). Šablónu s ukážkovými
    kľúčmi nájdeš v [`config/kyberware.Local.json.example`](https://github.com/PRAESTAR/Kyberware/blob/develop/config/kyberware.Local.json.example).

!!! tip "Verziu a build nasadenia zistíš cez `GET /api/admin/info`"
    Vráti verziu, git commit a čas buildu — užitočné na overenie, čo presne beží.

### Zapnutie SSO loginu (Microsoft Entra) — voliteľné

Web štandardne beží anonymne. Na zapnutie prihlasovania ([ADR-0010](../architecture/decisions/0010-web-sso-oidc.md)):

1. V Entra zaregistruj **web app** s redirect URI **`https://<tvoj-host>/signin-oidc`** a vytvor **client secret**.
2. Do **`config/kyberware.Local.json`** (alebo ENV) daj `TenantId`, `ClientId`, **`ClientSecret`**
   a nastav `Authentication:Enabled = true`. Secret **nikdy** do `kyberware.json` v gite.
3. Po reštarte IIS app poolu web pri otvorení presmeruje na **Microsoft login**; po prihlásení
   vráti prázdne 200. `/api/admin/health` ostáva anonymné (pre probes).

Pri IIS in-process nezabudni mať redirect URI presne podľa verejnej URL (`https://…/signin-oidc`).
Plný postup (registrácia, scopes): [SSO návod](../development/sso-microsoft-entra.md).

---

## Krok 5 — Spustenie {#krok-5-spustenie}

Máš dve cesty: **(A) rýchle spustenie cez Kestrel** na overenie, a **(B) produkčné
hostovanie cez IIS**.

### A) Rýchle spustenie cez Kestrel (na overenie)

Najjednoduchší spôsob — priamo zo zdrojákov (SDK už máš):

```powershell
cd C:\Kyberware

# Hlavná aplikácia (SPA + admin API) na všetkých sieťových rozhraniach, port 5000
$env:ASPNETCORE_ENVIRONMENT = "Production"
dotnet run --project src\Kyberware.Web --configuration Release --urls "http://0.0.0.0:5000"
```

- `--urls "http://0.0.0.0:5000"` — počúva na všetkých adresách (dostupné aj z iných strojov v sieti).
  Pre len lokálny prístup použi `http://localhost:5000`.
- Okno nechaj otvorené — kým beží, aplikácia je dostupná. `Ctrl+C` ju zastaví.

**Spustenie z publish artefaktov** (stabilnejšie, bez SDK pri ďalších štartoch):

```powershell
cd C:\Kyberware
dotnet publish src\Kyberware.Web\Kyberware.Web.csproj -c Release -o C:\Kyberware\publish\web

cd C:\Kyberware\publish\web
$env:ASPNETCORE_ENVIRONMENT = "Production"
dotnet .\Kyberware.Web.dll --urls "http://0.0.0.0:5000"
```

Ak chceš sprístupniť port zvonku, otvor ho vo firewalle:

```powershell
New-NetFirewallRule -DisplayName "Kyberware Web 5000" -Direction Inbound `
    -LocalPort 5000 -Protocol TCP -Action Allow
```

!!! tip "HTTPS pri rýchlom spustení"
    Kestrel quick-run používaj cez **HTTP**. Pre HTTPS s dôveryhodným certifikátom použi
    IIS (možnosť B) — vývojový `dotnet dev-certs` certifikát nie je na serveri dôveryhodný.

### B) Produkčné hostovanie cez IIS

Pre trvalú prevádzku (auto-štart, HTTPS, app pool, recyklácia) použi IIS. Postup je
v samostatnom runbooku: **[IIS — konfigurácia a runbook](iis.md)**.

V skratke:

1. Nainštaluj **ASP.NET Core 10.0 Hosting Bundle** (`https://aka.ms/dotnet/10.0/dotnet-hosting-win.exe`) + `iisreset`.
2. `dotnet publish` oboch hostiteľov (`Kyberware.Web`, `Kyberware.Api`) do `C:\inetpub\kyberware\web` a `...\api`.
3. Vytvor app pooly typu **No Managed Code** a IIS sites s HTTPS certifikátom.
4. Skopíruj `appsettings.Production.json` a nastav `ASPNETCORE_ENVIRONMENT=Production`.

### (Voliteľné) Spustenie aj REST API

`Kyberware.Api` je samostatná aplikácia — spustíš ju rovnako, len iný projekt a port:

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Production"
dotnet run --project src\Kyberware.Api --configuration Release --urls "http://0.0.0.0:5001"
```

---

## Krok 6 — Overenie, že beží

Kým aplikácia beží, otvor **druhé** PowerShell okno a over health endpoint:

```powershell
# Kyberware.Web (port z kroku 5)
Invoke-RestMethod http://localhost:5000/api/admin/health
```

Očakávaná odpoveď:

```json
{ "status": "ok", "service": "Kyberware.Web", "environment": "Production", "version": "1.0.0", "utcNow": "..." }
```

Ďalšie kontroly:

```powershell
# Admin konfigurácia (citlivé hodnoty sú maskované)
Invoke-RestMethod http://localhost:5000/api/admin/configuration

# Ak beží aj API (port 5001) — verejné endpointy sú verzované pod /api/v1
Invoke-RestMethod http://localhost:5001/api/v1/health
```

!!! note "Core 1.0.0 je headless — prehliadač ukáže prázdnu stránku"
    Koreň (`http://<adresa-servera>:5000/`) zámerne vracia **prázdne HTTP 200** — SPA admin UI
    sa v Core verzii ešte neservuje (zapne sa v ďalšej verzii; WASM bundle je už súčasťou
    publish artefaktov). Beh systému overuješ cez health endpointy vyššie.

---

## Riešenie problémov

| Symptóm | Príčina | Riešenie |
| --- | --- | --- |
| `dotnet` nie je rozpoznané | PATH sa neaktualizoval | Otvor nové okno / reštartuj server; over `C:\Program Files\dotnet\` v `PATH` |
| Build padne na verzii SDK | `global.json` vyžaduje 10.0.2xx | Doinštaluj správne SDK (krok 1) alebo uprav `global.json` |
| `Database:SqlServer:ConnectionString nie je nastavený` | Chýba SQL connection string | Doplň ho do `config/kyberware.json` / `kyberware.Production.json` (krok 4) |
| Aplikácia naštartuje, ale Configuration/dáta hlásia timeout | SQL/Mongo nie je dostupný | Over sieť: `Test-NetConnection <sql-host> -Port 1433` a `... -Port 27017` |
| `Address already in use` / port obsadený | Iný proces drží port | Zmeň `--urls` na iný port, alebo nájdi proces: `Get-NetTCPConnection -LocalPort 5000` |
| Nedostupné z iného stroja | Firewall / binding na localhost | Použi `--urls http://0.0.0.0:PORT` + firewall pravidlo (krok 5A) |
| Cez IIS chyba `502.5` | Chýba Hosting Bundle / zlé prostredie | Nainštaluj Hosting Bundle, `iisreset`, pozri Event Viewer → Application |
| WASM SPA sa nenačíta (404 na `_framework`) | Zlé permissions na statické súbory | `icacls` na `wwwroot\_framework\`; pri IIS over app pool identitu |

### Kde sú logy

- **Konzola** — pri Kestrel quick-run priamo v okne.
- **Súborové logy** — `logs\kyberware-web-YYYYMMDD.log` v adresári aplikácie.
- **Windows Event Log** — Event Viewer → Windows Logs → Application → zdroj `Kyberware.Web` / `Kyberware.Api`.

---

## Súvisiace dokumenty

- [Deployment — prehľad](overview.md) — architektúra nasadenia, checklist.
- [IIS — konfigurácia a runbook](iis.md) — detailné produkčné hostovanie.
- [Publish — build a balenie](publish.md) — publish skripty, CI návrh, AOT.
- [Referencia → Konfigurácia](../reference/configuration.md) — všetky konfiguračné kľúče.
