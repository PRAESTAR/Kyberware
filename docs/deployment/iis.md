# IIS — konfigurácia a runbook

Tento dokument popisuje **počiatočnú konfiguráciu IIS** pre nasadenie Kyberware a operatívny runbook.
Od [ADR-0019](../architecture/decisions/0019-desktop-client-architecture.md) je nasadenie
**jedna IIS aplikácia** (`Kyberware.Api`) — natívny desktop klient, mobil aj partneri sa naň
pripájajú rovnako.

## Krok 1 — Inštalácia hosting bundle

Stiahni a nainštaluj **ASP.NET Core 10.0 Hosting Bundle**:

```powershell
# v PowerShell ako Administrator
$url = "https://aka.ms/dotnet/10.0/dotnet-hosting-win.exe"
Invoke-WebRequest -Uri $url -OutFile dotnet-hosting.exe
Start-Process -FilePath .\dotnet-hosting.exe -ArgumentList "/install","/quiet","/norestart" -Wait

# reštart IIS
iisreset
```

Overenie:

```powershell
Get-ChildItem "C:\Program Files\dotnet\shared\Microsoft.AspNetCore.App"
```

## Krok 2 — Štruktúra priečinkov

```text
C:\inetpub\kyberware\
├── api\           # Kyberware.Api publish
└── logs\          # Serilog logy
```

App pool má **plný prístup** na `api/`, write prístup na `logs/`.

## Krok 3 — App pool

```powershell
Import-Module WebAdministration

New-WebAppPool -Name "Kyberware.Api"
Set-ItemProperty IIS:\AppPools\Kyberware.Api -Name "managedRuntimeVersion" -Value ""
Set-ItemProperty IIS:\AppPools\Kyberware.Api -Name "processModel.identityType" -Value "NetworkService"
```

**No Managed Code**, Integrated pipeline, Identity `NetworkService` / MSA podľa politiky prostredia.

## Krok 4 — Site

```powershell
New-Website -Name "Kyberware.Api" `
    -PhysicalPath "C:\inetpub\kyberware\api" `
    -ApplicationPool "Kyberware.Api" `
    -Port 443 `
    -HostHeader "api.kyberware.example.local" `
    -Ssl
```

## Krok 5 — HTTPS certifikát

Importuj certifikát z .pfx alebo enterprise CA a priraď k binding-u:

```powershell
$cert = Import-PfxCertificate -FilePath "C:\certs\kyberware.pfx" `
    -CertStoreLocation Cert:\LocalMachine\My `
    -Password (Read-Host -AsSecureString)

New-WebBinding -Name "Kyberware.Api" -Protocol "https" -Port 443 -SslFlags 1 -HostHeader "api.kyberware.example.local"
$bind = Get-WebBinding -Name "Kyberware.Api" -Protocol "https"
$bind.AddSslCertificate($cert.Thumbprint, "MY")
```

## Krok 6 — Konfiguračné súbory

`config/kyberware.json` je už súčasťou publishu. Pre **production hodnoty** skopíruj vedľa
neho `kyberware.Production.json` (prepisuje len uvedené kľúče) do
`C:\inetpub\kyberware\api\kyberware.Production.json`.

V environment variables app pool-u:

```powershell
Set-ItemProperty IIS:\AppPools\Kyberware.Api -Name "environmentVariables" -Value @{
    ASPNETCORE_ENVIRONMENT = "Production"
}
```

## Krok 7 — DB prístup

Ak app pool beží pod **NetworkService** alebo **MSA**, pridaj login do MS SQL:

```sql
USE master;
CREATE LOGIN [DOMAIN\KyberwareApiMSA$] FROM WINDOWS;
USE Kyberware;
CREATE USER [DOMAIN\KyberwareApiMSA$] FOR LOGIN [DOMAIN\KyberwareApiMSA$];
ALTER ROLE db_datareader ADD MEMBER [DOMAIN\KyberwareApiMSA$];
ALTER ROLE db_datawriter ADD MEMBER [DOMAIN\KyberwareApiMSA$];
```

## Krok 8 — Update feed pre desktop klienta

Desktop klient sa aktualizuje sám z **update feedu** na tomto IIS
([ADR-0020](../architecture/decisions/0020-client-auto-update-velopack.md), celý proces
v [Delivery klienta](client-delivery.md)). Jednorazové nastavenie:

```powershell
# 1) feed priecinok (sem sa nasadzuju vydania klienta)
New-Item -ItemType Directory -Force C:\inetpub\kyberware-klient-feed

# 2) virtualny adresar pod existujucim site (staticky obsah, anonymne citanie)
New-WebVirtualDirectory -Site "Kyberware.Api" -Name "kyberware-klient" `
    -PhysicalPath "C:\inetpub\kyberware-klient-feed"

# 3) MIME typ pre Velopack balicky (IIS .nupkg defaultne nepozna)
& $env:windir\system32\inetsrv\appcmd.exe set config /section:staticContent `
    /+"[fileExtension='.nupkg',mimeType='application/octet-stream']"
```

Nasadenie nového vydania robí [`scripts/publish-client-feed.ps1`](client-delivery.md#krok-za-krokom);
klientom sa do `clientsettings.json` nastaví
`"updateFeedUrl": "https://<server>/kyberware-klient/"`.

## Operatívny runbook

### Recyklácia app pool-u

```powershell
Restart-WebAppPool -Name "Kyberware.Api"
```

### Health check

```powershell
Invoke-RestMethod https://api.kyberware.example.local/api/v1/health
```

### Logy

- `C:\inetpub\kyberware\api\logs\kyberware-YYYYMMDD.log`
- Event Viewer → Windows Logs → Application → Source `Kyberware.Api`.

### Diagnostika

| Symptóm | Pravdepodobná príčina | Akcia |
| --- | --- | --- |
| `502.5` z IIS | Hosting bundle chýba alebo runtime v `Production` modu | `iisreset`, skontroluj Event Log → ASP.NET Core Module |
| `/api/v1/admin/*` vracia 404 v produkcii | Auth vypnutá — diagnostika sa v produkcii bez auth zámerne nemapuje | Zapni `Authentication:Enabled` alebo použi Development pre lokálnu diagnostiku |
| MS SQL timeout | Sieť / firewall | Test cez `Test-NetConnection` na port 1433 |
| Mongo timeout | DNS / IP | `Test-NetConnection` na 27017 |
