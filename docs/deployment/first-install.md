# Prvá inštalácia (rýchly štart)

Najkratšia cesta od čistého stroja k **bežiacemu Kyberware `1.0.0`**. Cieľ: za pár minút
overiť, že systém naštartuje a odpovedá. Databázy **nie sú** potrebné na prvé spustenie
(pripojenie je lazy). Všetky príkazy sú v **PowerShell**.

!!! tip "Kompletné / produkčné varianty"
    Tu je len happy-path rýchly štart. Detailné varianty:
    [od nuly na serveri](windows-server-build-run.md) · [produkčné IIS hostovanie](iis.md) ·
    [HW/SW požiadavky](requirements.md) · [všetky konfiguračné kľúče](../reference/configuration.md).

---

## 1. Nainštaluj .NET 10 SDK

Potrebuješ **SDK** (kompilujeme zo zdrojákov), nie len runtime.

```powershell
winget install Microsoft.DotNet.SDK.10 --silent --accept-source-agreements
# alebo inštalátor z https://dotnet.microsoft.com/download/dotnet/10.0
```

Otvor **nové** PowerShell okno a over (musíš vidieť `10.0.2xx`):

```powershell
dotnet --version
```

## 2. Získaj zdrojový kód

```powershell
cd C:\
git clone https://github.com/PRAESTAR/Kyberware.git
cd C:\Kyberware
git checkout 1.0.0          # alebo develop pre najnovšie
```

(Bez Gitu: na GitHube **Code → Download ZIP**, rozbaľ do `C:\Kyberware`.)

## 3. Skompiluj

```powershell
dotnet restore Kyberware.slnx
dotnet build   Kyberware.slnx -c Release --no-restore
```

Očakávaný výsledok: **`Build succeeded. 0 Error(s)`**.

## 4. (Voliteľné) Minimálna konfigurácia

Na **prvé spustenie netreba nič meniť** — appka naštartuje aj bez databáz. Reálne hodnoty
(SQL/Mongo connection stringy) sú v `config/kyberware.json`; **tajomstvá** daj do
`config/kyberware.Local.json` (ignorované gitom) alebo do ENV — **nikdy do gitu**. Šablónu s
ukážkovými kľúčmi nájdeš v [`config/kyberware.Local.json.example`](https://github.com/PRAESTAR/Kyberware/blob/develop/config/kyberware.Local.json.example)
— skopíruj ju a doplň reálne hodnoty.

!!! warning "SSO a MCP control plane sú defaultne bezpečné"
    `Authentication:Enabled = false` (web beží anonymne) a MCP je v režime `Passive`
    (len pozoruje). Control plane MCP je vypnutý, kým nenastavíš master-heslo verifier
    (`Mcp:Control:Verifier` v Local.json/ENV) — viď [MCP](../architecture/mcp.md).

## 5. Spusti

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Production"
dotnet run --project src\Kyberware.Api --configuration Release --urls "http://0.0.0.0:5000"
```

Okno nechaj otvorené (kým beží, appka je dostupná; `Ctrl+C` zastaví).

## 6. Over, že beží

V **druhom** okne:

```powershell
Invoke-RestMethod http://localhost:5000/api/v1/health
```

Očakávaná odpoveď:

```json
{ "status": "ok", "service": "Kyberware.Api", "environment": "Production", "version": "1.0.0", "utcNow": "..." }
```

!!! note "`Kyberware.Api` je jediný hostiteľ"
    Od [ADR-0019](../architecture/decisions/0019-desktop-client-architecture.md) je `Kyberware.Api`
    jediná spustiteľná časť — obsluhuje verejné aj admin endpointy. Natívny klient (desktop, mobil)
    sa naň pripája cez HTTPS. Beh overuješ health endpointom vyššie.

---

## Čo ďalej

| Chcem... | Pozri |
| --- | --- |
| Trvalú prevádzku (HTTPS, auto-štart, app pool) | [IIS — runbook](iis.md) |
| Nainštalovať desktop klienta používateľom | [Natívny klient](desktop-client.md) · [Delivery klienta](client-delivery.md) (Setup.exe + auto-update feed) |
| Pripojiť MS SQL / MongoDB | [Konfigurácia](../reference/configuration.md), [Dáta](../data/overview.md) |
| Zapnúť Microsoft SSO login | [Microsoft Entra SSO](../development/sso-microsoft-entra.md) |
| Zapnúť a ovládať bezpečnostné jadro | [MCP — riadiace jadro](../architecture/mcp.md) |
| Spustiť na serveri úplne od nuly | [Windows Server (od nuly)](windows-server-build-run.md) |
