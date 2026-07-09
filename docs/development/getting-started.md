# Začíname — vývojárske prostredie

Tento dokument je rýchly štart pre nového vývojára.

## Predpoklady

| Nástroj | Verzia | Účel |
| --- | --- | --- |
| Windows 10/11 alebo Server | — | OS |
| .NET SDK | **10.0.203** alebo novší 10.0.x | build / run |
| Git | aktuálna | clone, commit |
| PowerShell | 5.1+ alebo 7+ | skripty |
| LibMan CLI | aktuálna | front-end závislosti |
| Visual Studio 2022 alebo Rider 2024.3+ | — | IDE |
| MS SQL Server (LocalDB stačí) | 2019/2022 | DB |
| MongoDB | 7.0 | DB |
| MkDocs Material (Python 3.12+) | — | dokumentácia |

## Klonovanie

```powershell
git clone https://github.com/PRAESTAR/Kyberware.git
cd Kyberware

# develop branch je integračná vetva pre vývoj (Git-flow)
git checkout develop
```

## Inštalácia .NET SDK

Ak nemáš .NET 10 SDK:

```powershell
winget install Microsoft.DotNet.SDK.10
```

Overenie:

```powershell
dotnet --list-sdks
# musí obsahovať 10.0.203 alebo novší 10.0.x
```

## Inštalácia LibMan

```powershell
dotnet tool install --global Microsoft.Web.LibraryManager.Cli
```

## Obnova závislostí

```powershell
# .NET balíčky
dotnet restore Kyberware.slnx
```

Front-end nemá samostatné závislosti — štýly sú vlastné CSS (`wwwroot/css/app.css`), žiadny libman ani CDN.

## Build

```powershell
dotnet build Kyberware.slnx -c Debug
```

Očakávaný výsledok: `Build succeeded. 0 Warning(s) 0 Error(s)`.

## Testy

```powershell
dotnet test Kyberware.slnx --no-build
```

## Spustenie aplikácie

```powershell
dotnet run --project src/Kyberware.Api
```

`Kyberware.Api` je jediný hostiteľ ([ADR-0019](../architecture/decisions/0019-desktop-client-architecture.md)) — obsluhuje verejné integračné API (`/api/v1/*`) aj admin endpointy (`/api/v1/admin/*`). Beh overíš cez `GET /api/v1/health`.

## Lokálne DB

### MS SQL LocalDB

LocalDB sa inštaluje s Visual Studio. Pripojenie:

```text
Server=(localdb)\MSSQLLocalDB;Database=Kyberware;Trusted_Connection=True
```

Aktualizuj `config/kyberware.Local.json` (gitignored):

```json title="config/kyberware.Local.json"
{
  "Database": {
    "SqlServer": {
      "ConnectionString": "Server=(localdb)\\MSSQLLocalDB;Database=Kyberware;Trusted_Connection=True;TrustServerCertificate=True"
    }
  }
}
```

### MongoDB cez Docker

```powershell
docker run --name kyberware-mongo -p 27017:27017 -d mongo:7
```

Default connection string `mongodb://localhost:27017` z `config/kyberware.json` bude fungovať.

## Spustenie dokumentácie lokálne

```powershell
pip install -r requirements-docs.txt
mkdocs serve
# otvor http://127.0.0.1:8000
```

## IDE odporúčania

### Visual Studio

- Workloads: **ASP.NET and web development**, **.NET desktop**, **Data storage and processing**.
- Extensions: **EF Core Power Tools** (migrácie cez GUI), **Web Compiler 2022+** (ak budeme mať SCSS).

### Rider / VS Code

- Plugin **C# Dev Kit** (VS Code).
- Plugin **Razor / Blazor**.

## SSO login (Microsoft Entra)

Štandardne je auth **vypnutá** (`Authentication:Enabled = false`) — `Kyberware.Api` beží anonymne.
Keď chceš **otestovať JWT Bearer overenie** ([ADR-0006](../architecture/decisions/0006-microsoft-entra-sso.md), model natívneho klienta v [ADR-0019](../architecture/decisions/0019-desktop-client-architecture.md)):

1. V Entra zaregistruj **`Kyberware.Api`** ako resource server (žiadny redirect URI, `Expose an API` scope `access_as_user`).
2. Doplň hodnoty do `config/kyberware.Local.json` (git-ignored):

   ```json title="config/kyberware.Local.json"
   {
     "Authentication": {
       "Enabled": true,
       "MicrosoftEntra": {
         "TenantId": "<TENANT-GUID>",
         "ClientId": "<KYBERWARE.API-CLIENT-ID>",
         "Audience": "api://kyberware-api"
       }
     }
   }
   ```
3. Spusti `Kyberware.Api` a zavolaj `GET /api/v1/admin/info` s `Authorization: Bearer <token>` —
   bez hlavičky dostaneš `401`. Health (`GET /api/v1/health`) ostáva anonymné.

Plná registrácia (vrátane natívneho public-client + PKCE) a postup: [SSO návod](sso-microsoft-entra.md).

## Troubleshooting

| Problém | Riešenie |
| --- | --- |
| `dotnet` nenájdený | Restart shell po inštalácii SDK; PATH sa neaktualizoval |
| `libman: command not found` | Pridaj `%USERPROFILE%\.dotnet\tools` do PATH |
| `NU1903` security warning | Skontroluj `Directory.Packages.props` — pinneme bezpečné verzie tranzitívnych závislostí |
| Build trvá dlho | `dotnet build` cachuje; dlho je iba prvý build / po čistom checkout-e |
