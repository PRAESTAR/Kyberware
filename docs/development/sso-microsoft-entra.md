# Microsoft Entra SSO — krokový sprievodca

Rozhodnutie zachytené v [ADR-0006](../architecture/decisions/0006-microsoft-entra-sso.md). Tento dokument popisuje **infraštruktúru ktorá je v repe pripravená** a **postup zapnutia** pri nasadení.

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

### 1.2 Kyberware Web admin (resource server)

- **Name:** `Kyberware.Web`
- Postup ako vyššie, scope `access_as_user`.
- Application ID URI: `api://kyberware-web`.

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

```json
{
  "Authentication": {
    "Enabled": true,
    "MicrosoftEntra": {
      "Instance": "https://login.microsoftonline.com/",
      "TenantId": "<TENANT-GUID>",
      "ClientId": "<KYBERWARE.WEB-CLIENT-ID>",
      "Domain": "kontoso.onmicrosoft.com",
      "Audience": "api://kyberware-web",
      "DefaultScope": "access_as_user"
    }
  }
}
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
