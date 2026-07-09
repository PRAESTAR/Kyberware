# Konfigurácia — referenčný prehľad

Kyberware má **jeden centrálny konfiguračný súbor** `config/kyberware.json`, ktorý číta
jediný hostiteľ `Kyberware.Api` ([ADR-0019](../architecture/decisions/0019-desktop-client-architecture.md)).
Je to **jediný zdroj pravdy** pre nastavenia, ktoré určujú správanie aplikácie.

!!! info "Pozri aj"
    Typovaný kontrakt `KyberwareOptions` a validátor sú v
    `src/Kyberware.Shared/Configuration/`.

## Vrstvy a poradie

Efektívna konfigurácia vzniká vrstvením (neskoršia vyhráva):

1. **`config/kyberware.json`** — základ, commitnutý. Určuje všetko.
2. **`config/kyberware.<Environment>.json`** — override pre `ASPNETCORE_ENVIRONMENT` (`Development`, `Production`, …).
3. **`config/kyberware.Local.json`** — lokálne dev/secret overrides (gitignored, **neexistuje v repu**).
4. **Environment variables** — najvyššia priorita (re-aplikované za JSON vrstvami).
5. **Command-line** — `--Kľúč=Hodnota` pri spustení.

Súbory sa načítavajú z output adresára (kam ich kopíruje build), takže fungujú pri
`dotnet run` aj po `dotnet publish`.

!!! tip "Kam dávať secrets"
    Heslá, API kľúče a reálne connection stringy → **environment variables** alebo
    **`config/kyberware.Local.json`** (ignorované gitom). Commitnutý `kyberware.json`
    drží len ne-citlivé defaulty a štruktúru.

## Typovaný kontrakt + validácia

Celý config sa viaže na `KyberwareOptions` a **validuje pri štarte** (`ValidateOnStart`).
Ak chýba povinná hodnota (napr. connection string), aplikácia sa **nespustí** a chyba
sa prejaví okamžite — nie až za behu.

```csharp
builder.Services.AddOptions<KyberwareOptions>()
    .Bind(builder.Configuration)
    .ValidateOnStart();   // KyberwareOptionsValidator
```

## Sekcie

### `Application`

```json
{ "Application": { "Name": "Kyberware" } }
```

### `Database`

```json
{
  "Database": {
    "SqlServer": { "ConnectionString": "Server=.;Database=Kyberware;Trusted_Connection=True;TrustServerCertificate=True;Encrypt=True" },
    "Mongo": { "ConnectionString": "mongodb://localhost:27017", "Database": "Kyberware" }
  }
}
```

| Kľúč | Popis |
| --- | --- |
| `Database:SqlServer:ConnectionString` | MS SQL connection string pre EF Core |
| `Database:Mongo:ConnectionString` | URI MongoDB clusteru |
| `Database:Mongo:Database` | Názov databázy v rámci clusteru |

### `Authentication`

Microsoft Entra SSO. Detail: [ADR-0006](../architecture/decisions/0006-microsoft-entra-sso.md), [Vývoj → Microsoft Entra SSO](../development/sso-microsoft-entra.md).

```json
{
  "Authentication": {
    "Enabled": false,
    "MicrosoftEntra": {
      "Instance": "https://login.microsoftonline.com/",
      "TenantId": "",
      "ClientId": "",
      "Domain": "",
      "Audience": "",
      "DefaultScope": "access_as_user"
    }
  }
}
```

| Kľúč | Popis |
| --- | --- |
| `Authentication:Enabled` | Hlavný feature flag — keď `false`, hostiteľ beží anonymne |
| `Authentication:MicrosoftEntra:Instance` | Authority URL (verejný cloud `https://login.microsoftonline.com/`) |
| `Authentication:MicrosoftEntra:TenantId` | GUID Entra tenantu |
| `Authentication:MicrosoftEntra:ClientId` | App registration client ID hostiteľa |
| `Authentication:MicrosoftEntra:Audience` | Očakávaná audience v JWT (typicky `api://<clientId>`) |
| `Authentication:MicrosoftEntra:DefaultScope` | Required scope (typicky `access_as_user`) |

Natívny klient (desktop, mobil) má vlastnú lokálnu konfiguráciu (nie `kyberware.json` — ten je
serverový) — pozri [SSO sprievodcu](../development/sso-microsoft-entra.md).

### `Api`

```json
{
  "Api": {
    "BaseUrl": "",
    "Cors": { "AllowedOrigins": [] }
  }
}
```

| Kľúč | Popis |
| --- | --- |
| `Api:BaseUrl` | Voliteľná base URL verejného API (pre webview/hybrid klientov z iného hostu) |
| `Api:Cors:AllowedOrigins` | Povolené originy pre CORS (natívne klienty CORS nepotrebujú, ADR-0016) |

### `Client`

Kompatibilita natívneho klienta (ADR-0019 bod 4).

```json
{ "Client": { "MinSupportedVersion": "" } }
```

| Kľúč | Popis |
| --- | --- |
| `Client:MinSupportedVersion` | Minimálna podporovaná SemVer verzia klienta. Prázdne = kontrola vypnutá. Klient posiela svoju verziu v hlavičke `X-Client-Version`; ak je staršia, API vráti `426 Upgrade Required` |

### `Features`

Feature flagy (kľúč → zapnuté/vypnuté):

```json
{ "Features": { "NejakaFunkcia": false } }
```

### `Mcp`

Riadiace bezpečnostné jadro **MCP** (ADR-0014). Detail: [MCP](../architecture/mcp.md).

```json
{
  "Mcp": {
    "Mode": "Passive",
    "FailMode": "Open",
    "AlertThreshold": 70,
    "BaselineWindowSeconds": 60,
    "SoftActionThreshold": 150,
    "BlockThreshold": 250,
    "IntegrityEnabled": false,
    "Control": { "Verifier": "" }
  }
}
```

| Kľúč | Popis |
| --- | --- |
| `Mcp:Mode` | `Off` (no-op, nulová réžia) / `Passive` (pozoruje + odporúča) / `Active` (aplikuje reverzibilné akcie: throttle 429 / block 403). Typový default `Off`, seed `Passive` |
| `Mcp:FailMode` | správanie pri zlyhaní MCP: `Open` (beží ďalej — default) / `Closed` (request neprejde) |
| `Mcp:AlertThreshold` | rizikové skóre (0–100), od ktorého sa signál loguje ako **alert** (Warning). Default `70` |
| `Mcp:BaselineWindowSeconds` | dĺžka rolling okna pre baseline subjektu (s). Default `60` (F3) |
| `Mcp:SoftActionThreshold` | akumulované riziko subjektu v okne, od ktorého sa odporúča/aplikuje soft throttle. Default `150` (F3) |
| `Mcp:BlockThreshold` | akumulované riziko subjektu, od ktorého sa odporúča/aplikuje **hard block** (403). Default `250` (F4) |
| `Mcp:Honeypots` | decoy cesty — request na ne je definitívne škodlivý (riziko 100). Má rozumné defaulty (F5) |
| `Mcp:CanaryTokens` | nastražené tokeny — výskyt v requeste = únik/zneužitie (riziko 100). Default prázdne (F5) |
| `Mcp:IntegrityEnabled` | zapnúť periodický integrity self-check kritických súborov. Default `false` (F5) |
| `Mcp:Control:Verifier` | **sealed Argon2id verifier master hesla** control plane (mimo SSO). Prázdne = control plane vypnutý. **Patrí do `kyberware.Local.json`/ENV — nikdy do gitu.** |

### `Serilog`

Logovanie (Console + File + EventLog). Meno aplikácie (`Application`) sa nastavuje
**programovo** v `Kyberware.Api`, zvyšok je v configu.

```json
{
  "Serilog": {
    "Using": [ "Serilog.Sinks.Console", "Serilog.Sinks.File", "Serilog.Sinks.EventLog" ],
    "MinimumLevel": { "Default": "Information", "Override": { "Microsoft.AspNetCore": "Warning", "Microsoft.EntityFrameworkCore": "Warning" } },
    "WriteTo": [ { "Name": "Console" }, { "Name": "File", "Args": { "path": "logs/kyberware-.log", "rollingInterval": "Day", "retainedFileCountLimit": 14 } } ],
    "Enrich": [ "FromLogContext", "WithMachineName", "WithThreadId" ]
  }
}
```

### `AllowedHosts`

```json
{ "AllowedHosts": "*" }
```

V produkcii nahradiť konkrétnym DNS: `"kyberware.example.com;api.kyberware.example.com"`.

## Verzia a build

Verzia a build **nie sú v editovateľnom configu** — generujú sa pri builde do
`build-info.json` (commit + čas) z `Directory.Build.props` (`<Version>`). Za behu ich
číta `BuildInfo` (`Kyberware.Shared`); ak `build-info.json` chýba, použije sa
`AssemblyInformationalVersion`.

Sprístupnené cez **`GET /api/v1/admin/info`**:

```json
{
  "application": "Kyberware",
  "environment": "Production",
  "version": "1.0.0",
  "commit": "c7f2fd6",
  "builtUtc": "2026-06-21T18:51:54Z",
  "authenticationEnabled": false,
  "serverTimeUtc": "...",
  "minSupportedClientVersion": null
}
```

## Environment variables

| Premenná | Príklad | Účel |
| --- | --- | --- |
| `ASPNETCORE_ENVIRONMENT` | `Production` | Aktívny `kyberware.<Env>.json` |
| `ASPNETCORE_URLS` | `https://+:443;http://+:80` | URL bindings |
| `Database__SqlServer__ConnectionString` | `Server=...` | Override SQL connection |
| `Database__Mongo__ConnectionString` | `mongodb://...` | Override Mongo |
| `Authentication__Enabled` | `true` | Zapnutie SSO |

Nested kľúče v env premenných sa oddeľujú **dvoma podčiarknikmi** (`__`).

## Ako si pozrieť efektívnu konfiguráciu

- **`GET /api/v1/admin/info`** — verzia, build, prostredie, stav SSO.
- **`GET /api/v1/admin/configuration`** — celý dump efektívnej konfigurácie (citlivé hodnoty maskované).

## Maskovanie citlivých hodnôt

`/api/v1/admin/configuration` maskuje hodnoty kľúčov obsahujúcich `password`, `pwd`,
`secret`, `apikey`, `api_key`, `token`, `connectionstring` a `password=...` segmenty.
Logika: `src/Kyberware.Api/Endpoints/AdminConfigurationEndpoints.cs`.

## Pravidlá

1. **Nikdy** necommituj `config/kyberware.Local.json` (je v `.gitignore`).
2. **Nikdy** necommituj API kľúče, heslá, tokeny — do env vars / Local / user-secrets.
3. Citlivé hodnoty v produkcii — environment variables alebo Windows DPAPI.
4. Pri pridaní novej sekcie pridaj property do `KyberwareOptions` a **aktualizuj tento dokument**.
