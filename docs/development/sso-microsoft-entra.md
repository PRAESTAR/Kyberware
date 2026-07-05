# Microsoft Entra SSO — krokový sprievodca

Rozhodnutie zachytené v [ADR-0006](../architecture/decisions/0006-microsoft-entra-sso.md). Tento dokument popisuje **infraštruktúru ktorá je v repe pripravená** a **postup zapnutia** pri nasadení.

!!! note "Kyberware.Web = interaktívny OIDC web-app login (ADR-0010)"
    `Kyberware.Web` používa **server-side OpenID Connect web-app** login
    ([ADR-0010](../architecture/decisions/0010-web-sso-oidc.md)): pri štarte presmeruje na Microsoft
    a po prihlásení vráti prázdne 200. Potrebuje **redirect URI `<host>/signin-oidc`** a **client
    secret** (`Authentication:MicrosoftEntra:ClientSecret` do `kyberware.Local.json` / ENV — nikdy do
    gitu). `Kyberware.Api` ostáva resource API (JWT Bearer). Sekcie nižšie o SPA/MSAL platia až po
    zapnutí Blazor WASM klienta.

!!! warning "Výnimka — ovládanie MCP je mimo SSO"
    Bežné prihlasovanie do aplikácie ide cez Entra SSO. **Ovládanie [MCP](../architecture/mcp.md)
    (riadiaceho bezpečnostného jadra) je zámerne mimo SSO** — gate-uje ho **jedno master heslo**
    (break-glass), aby strážca nezávisel od stráženého a fungoval aj keď je IdP dole. Heslo nikdy
    v plaintexte/zdrojáku (sealed verifier, hodnota v `kyberware.Local.json`/ENV). Viď
    [ADR-0014](../architecture/decisions/0014-mcp-master-control-program.md).

## Stav pripravenosti

| Komponent | Stav |
| --- | --- |
| NuGet balíčky | nainštalované (`Microsoft.Identity.Web`, `Microsoft.Authentication.WebAssembly.Msal`) |
| Conditional registrácia v Web | hotová (`AddKyberwareAuthentication` v `src/Kyberware.Web/Authentication/`) |
| Conditional registrácia v Api | hotová (`AddKyberwareAuthentication` v `src/Kyberware.Api/Authentication/`) |
| MSAL v Web.Client | hotový (Program.cs, `TokenAttachingHandler`, `AnonymousAuthenticationStateProvider`) |
| Login/Logout UI | komponent `LoginDisplay` v navbar; `Pages/Authentication.razor` s `RemoteAuthenticatorView` |
| Health endpointy `[AllowAnonymous]` | hotové |
| Konfigurácia `Authentication:Enabled = false` | hotová |
| **Vyplnené Entra hodnoty (TenantId, ClientId)** | **chýba — dopĺňa sa pri nasadení** |
| **`Authentication:Enabled = true`** | **vypnuté úmyselne** |

## Rýchle spojazdnenie — len Web login (~5 minút)

Minimálna cesta k funkčnému Microsoft loginu na `Kyberware.Web` (bez API/SPA registrácií —
tie doplníš podľa krokov nižšie, keď budú treba):

1. **[entra.microsoft.com](https://entra.microsoft.com)** → *Identity → Applications →
   App registrations* → **New registration**:
    - Name: `Kyberware`, Supported account types: **Single tenant**,
    - Redirect URI: platforma **Web** = `http://localhost:1337/signin-oidc`
      (dev; HTTP je pre `localhost` povolené. Pre produkciu neskôr pridáš
      `https://<tvoj-host>/signin-oidc`).
2. Z **Overview** si skopíruj **Directory (tenant) ID** a **Application (client) ID**.
3. *Certificates & secrets* → **New client secret** → skopíruj **Value**
   (zobrazí sa len raz!).
4. Vytvor **`config/kyberware.Local.json`** (šablóna: `config/kyberware.Local.json.example`):

    ```json
    {
      "Authentication": {
        "Enabled": true,
        "MicrosoftEntra": {
          "TenantId": "<Directory (tenant) ID>",
          "ClientId": "<Application (client) ID>",
          "ClientSecret": "<Value zo secretu>"
        }
      }
    }
    ```

5. Spusti Web (`dotnet run --project src/Kyberware.Web`) a otvor `http://localhost:1337/` —
   presmeruje ťa na **Microsoft login**; po prihlásení sa vrátiš späť (prihlásená session).
   `GET /api/admin/health` ostáva anonymné (liveness).

!!! danger "Secret nikdy do gitu"
    `kyberware.Local.json` je gitignored — `ClientSecret` nesmie skončiť v `kyberware.json`
    ani v žiadnom commitnutom súbore.

## Krok 1 — App registrations v Entra

Vytvorte tri app registrations (alebo zopakujte podľa počtu prostredí):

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

### 1.2 Kyberware Web (web app — interaktívny login)

- **Name:** `Kyberware.Web`
- **Supported account types:** Single tenant (alebo podľa potreby)
- **Platform → Web**, **Redirect URI:** `https://kyberware.example.com/signin-oidc`
  (a pre dev `https://localhost:7114/signin-oidc`)
- **Front-channel logout URL** (voliteľné): `https://kyberware.example.com/signout-callback-oidc`
- **Certificates & secrets → New client secret** → hodnotu daj do `kyberware.Local.json`
  (`Authentication:MicrosoftEntra:ClientSecret`), **nikdy do gitu**.

Zaznamenajte: **Application (client) ID** a **Tenant ID**.

### 1.3 Kyberware SPA (public client)

- **Name:** `Kyberware.SPA`
- **Supported account types:** rovnako ako vyššie
- **Platform:** *Single-page application*
- **Redirect URIs:**
    - `https://kyberware.example.com/authentication/login-callback`
    - `https://kyberware.example.com/authentication/logout-callback`
    - (a pre dev: `https://localhost:7114/...` ako je Web hostiteľ)
- **API permissions:**
    - **Add a permission → My APIs → Kyberware.Api → access_as_user** (Delegated)
    - **Add a permission → My APIs → Kyberware.Web → access_as_user** (Delegated)
    - **Grant admin consent** (admin v tenante)

Zaznamenajte: **Application (client) ID** SPA.

## Krok 2 — Konfigurácia hostiteľov

Oba hostitelia zdieľajú centrálny `config/kyberware.json`. Production hodnoty daj do
`config/kyberware.Production.json`:

```json title="config/kyberware.Production.json (bez secretu)"
{
  "Authentication": {
    "Enabled": true,
    "MicrosoftEntra": {
      "Instance": "https://login.microsoftonline.com/",
      "TenantId": "<TENANT-GUID>",
      "ClientId": "<KYBERWARE.WEB-CLIENT-ID>",
      "Domain": "kontoso.onmicrosoft.com",
      "CallbackPath": "/signin-oidc"
    }
  }
}
```

Client secret **nikdy** nie je v gite — patrí do `config/kyberware.Local.json` (git-ignored) alebo ENV:

```json title="config/kyberware.Local.json"
{ "Authentication": { "MicrosoftEntra": { "ClientSecret": "<CLIENT-SECRET>" } } }
```

Keďže `Kyberware.Web` aj `Kyberware.Api` čítajú ten istý súbor, pri rôznych app
registráciách pre Web a Api použi pre Api override cez environment variable
(`Authentication__MicrosoftEntra__ClientId`, `__Audience`) alebo samostatný deployment config.

## Krok 3 — Konfigurácia Web.Client

V `src/Kyberware.Web.Client/wwwroot/appsettings.Production.json` (alebo override v environment-specific súbore):

```json
{
  "ApiBaseUrl": "https://api.kyberware.example.com",
  "Authentication": {
    "Enabled": true,
    "MicrosoftEntra": {
      "Authority": "https://login.microsoftonline.com/<TENANT-GUID>",
      "ClientId": "<KYBERWARE.SPA-CLIENT-ID>",
      "RedirectUri": "/authentication/login-callback",
      "PostLogoutRedirectUri": "/authentication/logout-callback",
      "Scopes": [
        "api://kyberware-web/access_as_user",
        "api://kyberware-api/access_as_user"
      ]
    }
  }
}
```

## Krok 4 — Smoke test

1. Spustiť Kyberware.Web (admin host) lokálne s `ASPNETCORE_ENVIRONMENT=Production` a vyššie uvedeným configom.
2. Otvoriť `https://localhost:7114/`.
3. Klik **„Prihlásiť cez Microsoft"** v pravom hornom rohu.
4. Overiť redirect na `login.microsoftonline.com`, prihlásenie, return na `/authentication/login-callback`.
5. Po prihlásení by mala stránka **„Konfigurácia"** úspešne načítať `/api/admin/configuration` (Bearer token sa pripojí cez `TokenAttachingHandler`).
6. V Network tabe overiť, že request má `Authorization: Bearer eyJ...` hlavičku.
7. V Entra Sign-in logs overiť záznam o prihlásení.

## Krok 5 — Rollback

Ak nastane problém:

1. Prepnúť `Authentication:Enabled = false` vo všetkých troch hostiteľoch.
2. Reštartovať app pooly v IIS.
3. Aplikácia ihneď bude prístupná anonymne (pre dočasnú prevádzku počas troubleshootingu).

## Konvencie

- **Žiaden endpoint nemá `[Authorize]` explicitne** — `FallbackPolicy` si rieši "default deny".
- **Health endpointy** majú explicitne `[AllowAnonymous]` (warmup probe).
- **Service-to-service integrácie** (B2B partneri volajúci `Kyberware.Api`) používajú **client credentials flow** — pre každého partnera samostatná app registration so správnymi rolami.

## Tipy a troubleshooting

| Symptóm | Diagnóza | Akcia |
| --- | --- | --- |
| `401 Unauthorized` na `/api/admin/configuration` | Token chýba alebo má zlý audience | Skontroluj `Authentication:MicrosoftEntra:Audience` v Web hostiteľovi a Scopes v WASM klientovi |
| Redirect loop pri login | RedirectUri v Entra app registrácii nezodpovedá konfigurácii | Pridaj presnú URL (vrátane `https://`) do Entra |
| `AADSTS65001: consent required` | Admin consent chýba pre delegated permissions | V Entra → App registrations → SPA → API permissions → **Grant admin consent** |
| WASM nevolá MSAL | `Authentication:Enabled` je false | Prepni v wwwroot/appsettings.json |
| Build fail po `Enabled=true` | Chýbajú TenantId/ClientId | `AddKyberwareAuthentication` validuje povinné polia |

Po zapnutí SSO doplníme stránku **Profile** s informáciami o aktuálnom používateľovi a jeho roliach (čerpané z Entra claims).
