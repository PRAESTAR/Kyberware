# Mobilné API (iOS / Android)

Príprava `Kyberware.Api` pre **natívne mobilné aplikácie** na najnovších iOS/Android. Rozhodnutie:
[ADR-0016](../architecture/decisions/0016-api-versioning-mobile.md).

!!! info "Stav"
    API je **resource-server** (JWT Bearer, Entra) — pre mobil pripravený. Verejné endpointy sú
    verzované pod **`/api/v1`**, chyby sú **ProblemDetails**, transport HTTPS+HSTS. Reálne biznis
    endpointy pribudnú; tieto konvencie platia pre ne dopredu.

## Verzovanie

Všetky verejné endpointy žijú pod **`/api/v1`** (napr. `GET /api/v1/health`). Breaking zmena → nová
verzia `/api/v2`, pričom `v1` beží **paralelne** počas deprecation okna. Mobilná appka tak neprestane
fungovať pri evolúcii API.

## Autentifikácia — OIDC Authorization Code + PKCE

Mobilná appka je **public client** (nemá client secret — v appke sa nedá utajiť), preto **PKCE**.

```text
[ Mobilná appka ]  --(1) /authorize + PKCE-->  [ Microsoft Entra ]
       |  <--(2) auth code (cez ASWebAuthenticationSession / Custom Tabs)
       |  --(3) /token + code_verifier-->  [ Entra ]  --(4) access token (JWT)
       |  --(5) GET /api/v1/... + Authorization: Bearer <JWT>-->  [ Kyberware.Api ]
```

| Platforma | Knižnica | Login UI | Redirect |
| --- | --- | --- | --- |
| **iOS** | **MSAL.iOS** | `ASWebAuthenticationSession` | custom scheme `msauth.<bundle-id>://auth` |
| **Android** | **MSAL.Android** | **Custom Tabs** | `msauth://<package>/<base64-signature-hash>` |

**Entra app registration (mobil):**

1. Nová **App registration** → **Mobile and desktop applications** (public client).
2. **Redirect URI** pre iOS (`msauth.<bundle-id>://auth`) a Android (`msauth://<package>/<hash>`).
3. **API permissions** → delegated scope `Kyberware.Api` (`access_as_user`), grant admin consent.
4. V appke MSAL nakonfiguruj `clientId`, `authority` (`https://login.microsoftonline.com/<tenant>`),
   `scopes` (`api://kyberware-api/access_as_user`).

API nepotrebuje žiadny špeciálny kód — overuje Bearer token rovnako ako pre web/službu.

## Transport (TLS) — povinné pre mobil

- **HTTPS + HSTS** je vynútené. **iOS ATS** vyžaduje TLS 1.2+; **Android** default blokuje cleartext.
- V produkcii žiadny HTTP endpoint; certifikát musí byť dôveryhodný (nie self-signed pre store buildy).

## Chyby — ProblemDetails (RFC 7807)

Chybové odpovede sú strojovo čitateľné:

```json
{ "type": "https://httpstatuses.io/401", "title": "Unauthorized", "status": 401, "traceId": "..." }
```

Mobilný klient sa rozhoduje podľa `status` + `title`; `traceId` pomáha pri diagnostike.

## CORS

Natívne appky **CORS nepotrebujú** (nie sú browser origin). Pre webview/hybrid (Capacitor, MAUI
BlazorWebView…) nastav povolené originy cez `Api:Cors:AllowedOrigins`.

## Ďalšie konvencie

- **Stránkovanie** povinné pre kolekcie (žiadne neohraničené odpovede) — mobil šetrí dáta/batériu.
- **OpenAPI** dokument (`/openapi/v1.json` v Develop) — generuj klienta (Swift/Kotlin) z neho.
- **Rate limiting** (ADR-0008) platí aj pre mobil — klient nech rieši `429` exponenciálnym backoffom.
- **MCP** (ADR-0014) sleduje aj mobilné requesty; pri zneužití throttle/block (`429`/`403`).

## Checklist pre mobilnú integráciu

- [ ] Entra public client + PKCE + redirect URI (iOS scheme / Android hash).
- [ ] MSAL.iOS / MSAL.Android, scope `api://kyberware-api/access_as_user`.
- [ ] Volania na `/api/v1/...` cez HTTPS s `Authorization: Bearer`.
- [ ] Spracovanie `401` (refresh/login), `429` (backoff), ProblemDetails.
- [ ] (webview) CORS originy v `Api:Cors:AllowedOrigins`.
