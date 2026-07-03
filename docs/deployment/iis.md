# IIS — konfigurácia a runbook

Tento dokument popisuje **počiatočnú konfiguráciu IIS** pre nasadenie Kyberware a operatívny runbook.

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
├── web\           # Kyberware.Web publish (servuje WASM)
├── api\           # Kyberware.Api publish
└── logs\          # spoločný adresár pre Serilog (alternatíva: per-site)
```

App pool má **plný prístup** na `web/` a `api/`, write prístup na `logs/`.

## Krok 3 — App pooly

Vytvor **dva app pooly** (každý site má svoj):

| Názov | .NET CLR | Pipeline | Identity |
| --- | --- | --- | --- |
| `Kyberware.Web` | **No Managed Code** | Integrated | LocalSystem / MSA / Network Service |
| `Kyberware.Api` | **No Managed Code** | Integrated | LocalSystem / MSA / Network Service |

PowerShell:

```powershell
Import-Module WebAdministration

# Web
New-WebAppPool -Name "Kyberware.Web"
Set-ItemProperty IIS:\AppPools\Kyberware.Web -Name "managedRuntimeVersion" -Value ""
Set-ItemProperty IIS:\AppPools\Kyberware.Web -Name "processModel.identityType" -Value "NetworkService"

# Api
New-WebAppPool -Name "Kyberware.Api"
Set-ItemProperty IIS:\AppPools\Kyberware.Api -Name "managedRuntimeVersion" -Value ""
Set-ItemProperty IIS:\AppPools\Kyberware.Api -Name "processModel.identityType" -Value "NetworkService"
```

## Krok 4 — Sites

```powershell
New-Website -Name "Kyberware.Web" `
    -PhysicalPath "C:\inetpub\kyberware\web" `
    -ApplicationPool "Kyberware.Web" `
    -Port 443 `
    -HostHeader "kyberware.example.local" `
    -Ssl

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

# binding pre Web
New-WebBinding -Name "Kyberware.Web" -Protocol "https" -Port 443 -SslFlags 1 -HostHeader "kyberware.example.local"
$bind = Get-WebBinding -Name "Kyberware.Web" -Protocol "https"
$bind.AddSslCertificate($cert.Thumbprint, "MY")
```

(Analogicky pre Api.)

## Krok 6 — Konfiguračné súbory

`config/kyberware.json` je už súčasťou publishu. Pre **production hodnoty** skopíruj vedľa
neho `kyberware.Production.json` (prepisuje len uvedené kľúče):

- `C:\inetpub\kyberware\web\kyberware.Production.json`
- `C:\inetpub\kyberware\api\kyberware.Production.json`

V environment variables app pool-u:

```powershell
Set-ItemProperty IIS:\AppPools\Kyberware.Web -Name "environmentVariables" -Value @{
    ASPNETCORE_ENVIRONMENT = "Production"
}
```

## Krok 7 — DB prístup

Ak app pool beží pod **NetworkService** alebo **MSA**, pridaj loginy do MS SQL:

```sql
USE master;
CREATE LOGIN [DOMAIN\KyberwareWebMSA$] FROM WINDOWS;
USE Kyberware;
CREATE USER [DOMAIN\KyberwareWebMSA$] FOR LOGIN [DOMAIN\KyberwareWebMSA$];
ALTER ROLE db_datareader ADD MEMBER [DOMAIN\KyberwareWebMSA$];
ALTER ROLE db_datawriter ADD MEMBER [DOMAIN\KyberwareWebMSA$];
```

## Operatívny runbook

### Recyklácia app pool-u

```powershell
Restart-WebAppPool -Name "Kyberware.Web"
Restart-WebAppPool -Name "Kyberware.Api"
```

### Health check

```powershell
Invoke-RestMethod https://kyberware.example.local/api/admin/health
Invoke-RestMethod https://api.kyberware.example.local/api/v1/health
```

### Logy

- `C:\inetpub\kyberware\web\logs\kyberware-web-YYYYMMDD.log`
- Event Viewer → Windows Logs → Application → Source `Kyberware.Web` / `Kyberware.Api`.

### Diagnostika

| Symptóm | Pravdepodobná príčina | Akcia |
| --- | --- | --- |
| `502.5` z IIS | Hosting bundle chýba alebo runtime v `Production` modu | `iisreset`, skontroluj Event Log → ASP.NET Core Module |
| WASM bundle 404 | Statické súbory nemajú permissions | `icacls` na `web/wwwroot/_framework/` |
| Configuration page prázdna | Endpoint `/api/admin/configuration` 404 | Skontroluj, že hostiteľ mapuje endpoint pred `MapFallbackToFile` |
| MS SQL timeout | Sieť / firewall | Test cez `Test-NetConnection` na port 1433 |
| Mongo timeout | DNS / IP | `Test-NetConnection` na 27017 |
