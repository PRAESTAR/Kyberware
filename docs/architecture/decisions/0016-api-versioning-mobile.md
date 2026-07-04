# ADR-0016: Verzovanie API a pripravenosť pre mobil (iOS/Android)

* **Status:** prijaté
* **Dátum:** 2026-06-27
* **Autor:** MAGØRS, organisation.

## Kontext

`Kyberware.Api` (verejné REST API) má slúžiť aj **natívnym mobilným aplikáciám** (iOS/Android,
najnovšie verzie OS). Mobilní klienti sa **nedajú prinútiť okamžite aktualizovať**, takže API musí
byť **verzované**. Treba zadefinovať aj autentifikáciu, transport (TLS) a formát chýb mobile-friendly.

## Rozhodnutie

- **Verzovanie cez URL cestu** — verejné endpointy pod **`/api/v1`** (napr. `/api/v1/health`).
  Breaking zmena → `/api/v2`, staré verzie bežia **paralelne** počas deprecation okna. Knižnicu
  `Asp.Versioning` zvážime, keď budú reálne viaceré verzie (zatiaľ bez ďalšej závislosti).
- **Autentifikácia** — API je **resource-server** (JWT Bearer, Microsoft Entra; [ADR-0006](0006-microsoft-entra-sso.md)).
  Mobilná appka = **Entra public client** + **OIDC Authorization Code + PKCE** (bez client secret),
  token cez **ASWebAuthenticationSession** (iOS) / **Custom Tabs** (Android), knižnice **MSAL.iOS /
  MSAL.Android**. API overuje Bearer token rovnako ako pre web/službu — žiadny špeciálny kód.
- **Transport** — výhradne **HTTPS + HSTS**. iOS **ATS** vyžaduje TLS 1.2+; Android default **blokuje
  cleartext**. Žiadny HTTP.
- **Chyby** — **RFC 7807 ProblemDetails** (strojovo čitateľné; `AddProblemDetails()` + `UseExceptionHandler()`).
- **CORS** — natívne appky CORS **nepotrebujú** (nie sú browser origin); webview/hybrid cez
  `Api:Cors:AllowedOrigins`.
- **Kontrakt** — **OpenAPI** dokument (v1) na generovanie klientov pre mobil.

## Dôsledky

### Pozitívne
- Stabilný `/api/v1` kontrakt — mobilné appky neprestanú fungovať pri evolúcii API.
- Štandardná, bezpečná mobilná autentifikácia (PKCE, žiadne secrety v appke).

### Negatívne / pozn.
- URL verzovanie je jednoduché, ale pri viacerých verziách bude treba disciplínu (alebo `Asp.Versioning`).

## Alternatívy
- **Header / media-type verzovanie** — menej viditeľné, ťažšie na cache/debug; zamietnuté pre jednoduchosť.
- **Bez verzovania** — nevhodné pre mobilných klientov, ktorých nemožno nútiť aktualizovať; zamietnuté.
- **Client secret v mobilnej appke** — secret sa nedá utajiť v appke; preto **PKCE (public client)**.
