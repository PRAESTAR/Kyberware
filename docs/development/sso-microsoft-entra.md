# Microsoft Entra SSO — krokový sprievodca

Rozhodnutie zachytené v [ADR-0006](../architecture/decisions/0006-microsoft-entra-sso.md), aktuálna
architektúra klienta v [ADR-0019](../architecture/decisions/0019-desktop-client-architecture.md).
Tento dokument popisuje **infraštruktúru ktorá je v repe pripravená** a **postup zapnutia** pri
nasadení.

!!! note "Jeden resource server, natívny public client (ADR-0019)"
    `Kyberware.Api` je **jediný hostiteľ** a **jediný resource server** (JWT Bearer,
    `AddMicrosoftIdentityWebApi`) — obsluhuje verejné integračné API aj admin endpointy
    (`/api/v1/admin/*`). Natívny klient (desktop, MAUI Blazor Hybrid; mobil, iOS/Android) je
    **public client** s **Authorization Code + PKCE** — rovnaký princíp ako mobilná príprava
    v [ADR-0016](../architecture/decisions/0016-api-versioning-mobile.md), žiadny client secret
    v appke. Historický interaktívny web-app login (`Kyberware.Web`, ADR-0010) je zrušený.

!!! warning "Výnimka — ovládanie MCP je mimo SSO"
    Bežné prihlasovanie do aplikácie ide cez Entra SSO. **Ovládanie [MCP](../architecture/mcp.md)
    (riadiaceho bezpečnostného jadra) je zámerne mimo SSO** — gate-uje ho **jedno master heslo**
    (break-glass), aby strážca nezávisel od stráženého a fungoval aj keď je IdP dole. Heslo nikdy
    v plaintexte/zdrojáku (sealed verifier, hodnota v `kyberware.Local.json`/ENV). Viď
    [ADR-0014](../architecture/decisions/0014-mcp-master-control-program.md).

## Stav pripravenosti

| Komponent | Stav |
| --- | --- |
| NuGet balíček `Microsoft.Identity.Web` | nainštalovaný v `Kyberware.Api` |
| Conditional registrácia v Api | hotová (`AddKyberwareAuthentication` v `src/Kyberware.Api/Authentication/`) |
| Health endpoint `[AllowAnonymous]` | hotový (`/api/v1/health`) |
| Konfigurácia `Authentication:Enabled = false` | hotová |
| **Vyplnené Entra hodnoty (TenantId, ClientId, Audience)** | **chýba — dopĺňa sa pri nasadení** |
| **`Authentication:Enabled = true`** | **vypnuté úmyselne** |
| Natívny klient (`Kyberware.Desktop`, MAUI Blazor Hybrid) | scaffold + MSAL.NET wiring hotové; potrebuje reálne Entra hodnoty cez inštalačný wizard |

## Krok 1 — App registrations v Entra

Vytvorte dve app registrations:

### 1.1 Kyberware API (resource server)

- **Name:** `Kyberware.Api`
- **Supported account types:** Single tenant (alebo multi-tenant podľa potreby)
- **Redirect URI:** *žiadne* (resource API neredirectuje)
- **Expose an API:**
    - **Application ID URI:** `api://kyberware-api` (alebo `api://<clientId>`)
    - **Add a scope:**
        - Scope name: `access_as_user`
        - Who can consent: Admins and users
        - Admin consent display name: `Access Kyberware API`
        - User consent display name: `Access Kyberware on your behalf`
        - State: Enabled

Zaznamenajte: **Tenant ID**, **Application (client) ID**.

### 1.2 Kyberware Client (public client — desktop + mobil)

- **Name:** `Kyberware.Client`
- **Supported account types:** rovnako ako API
- **Platform:** *Mobile and desktop applications* (public client, žiadny secret)
- **Redirect URI:** platformovo špecifický custom scheme/loopback podľa MSAL knižnice
  (MSAL.NET pre MAUI: `msal<clientId>://auth`; MSAL.iOS/MSAL.Android pre mobil podľa ADR-0016)
- **API permissions:**
    - **Add a permission → My APIs → Kyberware.Api → access_as_user** (Delegated)
    - **Grant admin consent** (admin v tenante)

Zaznamenajte: **Application (client) ID** klienta.

## Krok 2 — Konfigurácia Kyberware.Api

Production hodnoty daj do `config/kyberware.Production.json`:

```json title="config/kyberware.Production.json (bez secretu)"
{
  "Authentication": {
    "Enabled": true,
    "MicrosoftEntra": {
      "Instance": "https://login.microsoftonline.com/",
      "TenantId": "<TENANT-GUID>",
      "ClientId": "<KYBERWARE.API-CLIENT-ID>",
      "Audience": "api://kyberware-api",
      "Domain": "kontoso.onmicrosoft.com"
    }
  }
}
```

`Kyberware.Api` je čistý resource server — žiadny client secret, žiadny redirect URI, žiadne
cookie session. Validuje len JWT Bearer token vydaný Entrou.

## Krok 3 — Konfigurácia natívneho klienta

Natívny klient (MAUI Blazor Hybrid, `Kyberware.Desktop`) má vlastnú konfiguráciu (nie
`kyberware.json` — ten je serverový):

```json
{
  "Authentication": {
    "Authority": "https://login.microsoftonline.com/<TENANT-GUID>",
    "ClientId": "<KYBERWARE.CLIENT-CLIENT-ID>",
    "Scopes": ["api://kyberware-api/access_as_user"]
  },
  "ApiBaseUrl": "https://api.kyberware.example.com"
}
```

MSAL.NET získa token cez **Authorization Code + PKCE** (`PublicClientApplicationBuilder`,
interaktívne okno alebo systémový browser) a pripojí ho ako `Authorization: Bearer ...` na
každý request voči `Kyberware.Api`.

## Krok 4 — Smoke test

1. Spustiť `Kyberware.Api` lokálne s `ASPNETCORE_ENVIRONMENT=Production` (alebo Development s
   vyplnenými Entra hodnotami) a vyššie uvedeným configom.
2. Z klienta (alebo dočasne cez `curl`/Postman s manuálne získaným tokenom) zavolať
   `GET /api/v1/admin/info` s hlavičkou `Authorization: Bearer <token>`.
3. Overiť `200 OK` s prihlásenými dátami; bez hlavičky overiť `401 Unauthorized`.
4. V Entra Sign-in logs overiť záznam o prihlásení.

## Krok 5 — Rollback

Ak nastane problém:

1. Prepnúť `Authentication:Enabled = false` v `Kyberware.Api`.
2. Reštartovať app pool v IIS.
3. Aplikácia ihneď bude prístupná anonymne (pre dočasnú prevádzku počas troubleshootingu).

## Konvencie

- **Žiaden endpoint nemá `[Authorize]` explicitne** — `FallbackPolicy` si rieši "default deny".
- **Health endpoint** má explicitne `[AllowAnonymous]` (warmup probe).
- **Service-to-service integrácie** (B2B partneri volajúci `Kyberware.Api`) používajú **client
  credentials flow** — pre každého partnera samostatná app registration so správnymi rolami.

## Tipy a troubleshooting

| Symptóm | Diagnóza | Akcia |
| --- | --- | --- |
| `401 Unauthorized` na `/api/v1/admin/*` | Token chýba alebo má zlý audience | Skontroluj `Authentication:MicrosoftEntra:Audience` v `Kyberware.Api` a Scopes v klientovi |
| `AADSTS65001: consent required` | Admin consent chýba pre delegated permissions | V Entra → App registrations → Kyberware.Client → API permissions → **Grant admin consent** |
| MSAL nevie získať token | Redirect URI v Entra app registrácii nezodpovedá platformovej konfigurácii MSAL knižnice | Over presný formát URI pre danú platformu (MSAL.NET/iOS/Android) |
| Build fail po `Enabled=true` | Chýbajú TenantId/ClientId/Audience | `AddKyberwareAuthentication` validuje povinné polia |

Po zapnutí SSO doplníme v natívnom klientovi zobrazenie prihláseného používateľa (z Entra claims).
