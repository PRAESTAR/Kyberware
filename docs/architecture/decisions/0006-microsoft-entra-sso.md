# ADR-0006: Microsoft Entra SSO ako jediný spôsob prihlásenia

* **Status:** čiastočne supersedované [ADR-0019](0019-desktop-client-architecture.md)
* **Dátum:** 2026-04-29

!!! info "Čiastočne supersedované"
    Entra SSO ako jediný spôsob prihlásenia **ostáva platný**. Architektúra nižšie (Web.Client
    s MSAL.js, samostatný `Kyberware.Web` resource server, 3 app registrations Api/Web/SPA) je
    zrušená — [ADR-0019](0019-desktop-client-architecture.md) nahrádza ju **public client + PKCE**
    modelom pre natívny klient (rovnaký princíp ako mobil, ADR-0016), jediným resource serverom
    `Kyberware.Api`.

## Kontext

Kyberware spracúva integračné dáta a citlivé konfigurácie partnerov. Prístup do platformy musí byť centralizovaný, auditovateľný a kompatibilný s firemnou identitou používateľov. Prostredie zákazníka už používa **Microsoft Entra ID** (predtým Azure AD) pre Microsoft 365 a interné aplikácie.

Vlastný používateľský register (lokálne heslá) by:

- duplikoval identity managment, ktorý už existuje,
- pridal záťaž na rotáciu hesiel, multi-factor, account recovery,
- znižoval bezpečnosť (heslá v DB, vlastná auth logika).

## Rozhodnutie

**Jediný podporovaný spôsob prihlásenia bude Microsoft Entra SSO** (OIDC + OAuth2). Žiaden vlastný používateľský register, žiadne lokálne heslá.

Architektúra:

- **Kyberware.Web.Client (Blazor WASM)** používa **MSAL.js** (Microsoft.Authentication.WebAssembly.Msal). SPA získava access token z Entra cez **Authorization Code Flow + PKCE**.
- **Kyberware.Web (admin host)** je **Web API resource server** — prijíma JWT v `Authorization: Bearer ...` a validuje cez **Microsoft.Identity.Web** (`AddMicrosoftIdentityWebApi`).
- **Kyberware.Api (verejné API)** je rovnaký Web API resource server. Pre service-to-service integrácie použijeme client-credentials flow (oddelené app registrations partnerov).
- **Token attachment** — `TokenAttachingHandler` v Web.Client automaticky pripája Bearer token na každý odchádzajúci HTTP request.

## Implementácia (pripravené, vypnuté v configu)

V tomto kroku sme **iba pripravili infraštruktúru**:

- NuGet balíčky `Microsoft.Identity.Web 4.x` a `Microsoft.Authentication.WebAssembly.Msal 10.0.7`.
- Conditional registrácia cez `services.AddKyberwareAuthentication(IConfiguration)` v Web aj Api — keď `Authentication:Enabled = false`, registrácia sa preskočí a hostiteľ beží anonymne.
- V Web.Client conditional `AddMsalAuthentication(...)` v `Program.cs` plus `TokenAttachingHandler` ktorý sa aktivuje len pri zapnutom SSO. Ak je vypnuté, použije sa `AnonymousAuthenticationStateProvider`.
- Sekcia `Authentication` vo všetkých `appsettings.json` s `Enabled: false` a placeholdermi pre `TenantId`, `ClientId`, atď.
- Health endpointy (`/api/admin/health`, `/api/health`) majú `[AllowAnonymous]` — slúžia ako warmup probe aj v zapnutom SSO režime.

## Dôsledky

### Pozitívne

- **Centralizovaná identita** — používatelia sa prihlasujú existujúcim podnikovým účtom, MFA spravuje Entra.
- **Žiadne heslá v Kyberware** — nie sme target pre credential stuffing.
- **Auditovateľnosť** — Entra Sign-in logs zachytia každé prihlásenie.
- **Conditional Access** — admin tým môže zaviesť MFA, IP whitelisty, device compliance.
- **Žiaden onboarding/offboarding** — keď IT odstráni účet z Entra, prístup do Kyberware automaticky končí.

### Negatívne

- **Závislosť na Entra ID** — výpadok Entra znamená výpadok Kyberware (z pohľadu prihlásenia).
- **Konfiguračná nálož** — pre prvý zákaznícky deployment treba 2 app registrations (Web ako resource API + WASM SPA ako public client) a správne nastavené API permissions, scopes, redirect URIs.
- **Service-to-service integrácie** vyžadujú vlastný flow (client credentials) — nie sú riešené default Entra UI.

### Riziká

- **Cross-tenant deployment** — ak má zákazník vlastný tenant a chce, aby Kyberware tam bežalo, treba multi-tenant app registration. To je riešiteľné, ale vyžaduje rozhodnutie pri nasadení.
- **B2B partneri** — externí integrační partneri musia mať identitu v zákazníckom tenante (alebo cez B2B guest invite).

## Plán pre zapnutie

1. **App registrations v Entra:**
   - `Kyberware.Api` — Web API, expose scope `access_as_user`.
   - `Kyberware.Web` — Web API, expose scope `access_as_user`.
   - `Kyberware.SPA` — public client, redirect URIs `https://host/authentication/login-callback` a `/logout-callback`, API permissions na oba Web API scopes.
2. **Konfigurácia v `appsettings.Production.json`** — vyplniť `TenantId`, `ClientId`, `Authority`, `Scopes`.
3. **Prepnúť `Authentication:Enabled = true`** vo všetkých troch hostiteľoch.
4. **Smoke test** — overiť login flow, token sa použije pri volaní admin endpointu, JWT validácia prebehne.
5. **Nasadenie do produkcie** s rollback plánom.

Krokový postup: [Vývoj → Microsoft Entra SSO](../../development/sso-microsoft-entra.md).

## Alternatívy

- **Vlastné používateľské účty + ASP.NET Core Identity** — nepotrebné replikovanie Entra. Zamietnuté.
- **Windows Authentication (Kerberos)** — funguje na intranete, ale nie cez VPN bez DC kontaktu, problematické pre WASM SPA. Zamietnuté.
- **Auth0 / Okta** — duplicitný IdP keď máme Entra. Zamietnuté kvôli licenčným nákladom a duplicite.
- **Mixed mode (Entra + lokálne)** — komplikácia bez prínosu pre interné použitie.
