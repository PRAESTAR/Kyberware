# ADR-0010: Web SSO cez server-side OIDC (interaktívny login)

* **Status:** supersedované [ADR-0019](0019-desktop-client-architecture.md)
* **Dátum:** 2026-06-24
* **Autor:** MAGØRS, organisation.

!!! warning "Rozhodnutie už neplatí"
    `Kyberware.Web` (interaktívny OIDC web-app login popísaný nižšie) bol zrušený —
    [ADR-0019](0019-desktop-client-architecture.md) ho nahrádza natívnym desktop klientom
    s public client + PKCE modelom (rovnaký ako mobil, ADR-0016). Dokument ostáva ako historický záznam.

## Kontext

`Kyberware.Web` má pri štarte ukázať **jednoduchý Microsoft SSO login** a po prihlásení vrátiť
prázdnu stránku (HTTP 200). Doterajšia príprava ([ADR-0006](0006-microsoft-entra-sso.md)) mala Web
zaregistrovaný ako **resource API** (`AddMicrosoftIdentityWebApi`, JWT Bearer) — to validuje tokeny,
ale **nerobí interaktívny login** (neprihlásený dostane 401, nie redirect na Microsoft).

Pre tento fáza platí: **žiadne roly — „všetci môžu všetko"**, len musíš byť prihlásený.

## Rozhodnutie

- `Kyberware.Web` používa **server-side OIDC web-app** login:
  `AddMicrosoftIdentityWebApp` (OpenID Connect **authorization code flow** + **cookie** session).
- **`FallbackPolicy = RequireAuthenticatedUser`** → každá stránka (vrátane root / blank 200) je za
  prihlásením; výnimka je `/api/admin/health` (`[AllowAnonymous]`) pre IIS/monitoring probes.
- Neprihlásený používateľ → challenge → **redirect na Microsoft** → po logine cookie → návrat na
  pôvodnú cestu (prázdne 200).
- Celé je za feature flagom **`Authentication:Enabled`**: `false` = súčasný anonymný „blank" web
  (dev bez Entra creds), `true` = login gate.
- **Secrety** (`ClientSecret`) idú do `kyberware.Local.json` / ENV — nikdy do gitu. Redirect URI
  `<host>/signin-oidc` musí byť v Entra registrácii.
- **`Kyberware.Api`** (samostatný host pre externé integrácie) **ostáva na JWT Bearer** — tokenová
  auth pre programových konzumentov, nie interaktívny login.

## Dôsledky

### Pozitívne
- Jednoduchý Microsoft SSO login presne podľa zadania; žiadny vlastný login UI.
- Cookie session je vhodná pre server-rendrovaný web a budúce same-origin volania.
- Default-deny (ADR-0008) — nič nie je verejné okrem explicitného `[AllowAnonymous]`.

### Negatívne / pozn.
- Confidential web app vyžaduje **client secret** (alebo certifikát) — treba ho spravovať mimo gitu.
- Keď sa neskôr zapne Blazor WASM SPA, treba zladiť auth (same-origin cookie vs. WASM MSAL token);
  dovtedy je SPA vypnutá a web vracia prázdne 200 za loginom.

### Riziká
- Bez reálnej Entra registrácie login nefunguje end-to-end (čisto config). Pokrytie: audit testy
  overujú **autorizačný gate invariant** (neprihlásený → 401, health anonymné) cez stub schému.

## Alternatívy

- **Blazor WASM + MSAL** (client-side) — ukázalo by SPA UI, nie čisté prázdne 200, a SPA je vypnutá.
- **Len JWT Bearer** (ADR-0006 stav) — nerobí interaktívny redirect-login.
