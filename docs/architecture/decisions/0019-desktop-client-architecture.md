# ADR-0019: Natívny desktop klient nahrádza browser web UI

* **Status:** prijaté (fázovaná implementácia, Fáza 0 – Fáza 7 podľa interného plánu)
* **Dátum:** 2026-07-05
* **Autor:** MAGØRS, organisation.

## Kontext

Kyberware doteraz počítala s Blazor WebAssembly admin SPA servovaným cez `Kyberware.Web`
(prehliadač, interaktívny OIDC web-app login — [ADR-0002](0002-blazor-wasm.md),
[ADR-0010](0010-web-sso-oidc.md)). Pre bezpečnostne orientovaný interný nástroj je prehliadač
zbytočná plocha útoku (XSS, cudzie rozšírenia, JS runtime mimo našej kontroly) a nesie iné UX,
než aké chceme — dojem nainštalovaného, ľahkého klienta (ako majú bezpečnostné/AV appky), nie
webovú stránku.

Zároveň treba podporiť: jedného obchodného partnera (zatiaľ), budúce mobilné appky
([ADR-0016](0016-api-versioning-mobile.md) už pripravuje public client + PKCE model), prácu bez
pripojenia aspoň na čítanie, a budúci modul napojený na externé zdroje (napr. SharePoint).

## Rozhodnutie

### 1. `Kyberware.Web` a `Kyberware.Web.Client` sa rušia úplne

- Žiadny prehliadač, žiadne browser SPA. Existujúce Razor komponenty z `Kyberware.Web.Client`
  sa recyklujú do nového natívneho klienta (nezahadzujú sa).
- Admin API endpointy (`health`, `info`, `configuration`, `mcp`, `mcp/control`, `users`), dnes
  hostované v `Kyberware.Web`, sa presúvajú do **`Kyberware.Api`** a zjednocujú pod verzovaný
  kontrakt `/api/v1/admin/...` (ADR-0016) — `Kyberware.Api` sa stáva **jediným API hostiteľom**
  (desktop klient, mobil, budúce externé integrácie cez jeden hardenený vstup).
- **Supersede [ADR-0010](0010-web-sso-oidc.md)** (interaktívny web-app OIDC login) — nahrádza ho
  model podľa bodu 2. Čiastočne supersede [ADR-0002](0002-blazor-wasm.md) (Blazor WASM pre admin
  SPA) — dôvod „prečo Blazor" (typovosť, zdieľané DTO) ostáva platný, mení sa len spôsob
  doručenia (natívny Hybrid namiesto browser WASM).

### 2. Autentifikácia klienta — public client + PKCE (rovnaký model ako mobil)

- Entra app registration pre desktop klienta ako **public client**; MSAL.NET, PKCE authorization
  code flow, žiadny client secret v appke.
- `Kyberware.Api` funguje ako čistý **resource server** (JWT Bearer) pre všetkých klientov
  rovnako (desktop, mobil, partner).
- JIT provisioning ([ADR-0018](0018-user-administration.md) — správa používateľov) beží bezo
  zmeny — token nesie rovnaké `oid`.

### 3. Technológia a balenie klienta

- **MAUI Blazor Hybrid** (potvrdené, nie Avalonia) — Windows-first ([ADR-0005](0005-iis-windows-server-2019.md)),
  recyklácia existujúcich Razor komponentov.
- Nový projekt `Kyberware.Desktop` v riešení.
- **Inštalačný wizard** (nie tichá inštalácia): uvítanie → akceptácia proprietárnej licencie →
  zadanie/voľba adresy API servera (on-prem, nie fixný SaaS endpoint) → inštalácia → dokončenie.
  Rovnaký mechanizmus (napr. Velopack / MSIX + App Installer) rieši aj auto-update.

### 4. Verziovanie klienta — vlastné SemVer, nie 1:1 s jadrom

- Klient (a inštalačka ako jeden distribuovaný artefakt) má **vlastnú SemVer verziu** nezávislú
  od platformy — rovnaký princíp ako pri moduloch ([ADR-0017](0017-module-versioning.md)):
  *verziuj podľa životného cyklu, nie podľa priečinka*. Dôvod: klient sa aktualizuje na N
  strojoch postupne (auto-update, možná offline prestávka) — bežne bude existovať okno, kde
  starší klient hovorí s novším jadrom. Patch v jadre (napr. CVE oprava) nesmie vynucovať
  zbytočné prebalenie a redistribúciu klienta bez jedinej zmeny v ňom.
- **Kompatibilita sa neriadi cez DB register** (klient nie je modul v zmysle ADR-0017 — nie je
  serverová inštalácia, je to distribuovaný artefakt) — rieši sa cez existujúci **`/api/v1`
  kontrakt**: pokiaľ platforma nerobí breaking zmenu API, staršie aj novšie verzie klienta
  zostávajú funkčné. `config/kyberware.json` drží `Client:MinSupportedVersion` (analogicky
  k `Mcp:*` prahom); API pri hlavičke `X-Client-Version` staršej než minimum vráti jasné
  upozornenie/blokáciu namiesto tichého zlyhania.
- Pri prvom spoločnom vydaní môže verzia klienta začať na rovnakom čísle ako jadro — nie je to
  ale vynútené držať zamknuté navždy.

### 5. Offline režim — len čítanie

- Lokálna **šifrovaná cache** (SQLite/LiteDB; šifrovanie cez `Kyberware.Security` alebo OS DPAPI)
  drží posledný úspešne stiahnutý stav per pohľad (cache-aside).
- Bez pripojenia: banner „Offline — dáta z [čas]", servovanie z cache. **Žiadne zápisy offline**
  — tie vždy vyžadujú živé spojenie a čerstvý token.
- Cache sa purge-uje pri deaktivácii používateľa (nadväzuje na GDPR retenciu,
  [ADR-0011](0011-data-protection-gdpr.md)/[ADR-0018](0018-user-administration.md)).
- Offline zápis (fronta zmien, riešenie konfliktov) je **zámerne mimo scope** — doplní sa až pri
  konkrétnom workflowe, ktorý to reálne vyžaduje.

### 6. Externé dátové zdroje — SharePoint (budúci modul)

- Prístup cez Microsoft Graph API, **delegovaný** (appka koná ako prihlásený používateľ — vidí
  len to, na čo má v SharePointe prístup).
- Klient volá Graph **priamo**, nie cez `Kyberware.Api` — jediná zámerná výnimka z princípu
  „klient vždy cez náš server": delegovaný token je už orezaný presne na viditeľnosť
  používateľa, server by tu nepridal žiadnu ochranu navyše; SharePoint/Entra si vedú vlastný
  audit log.
- Ukladajú sa len **metadáta + odkaz** (názov, cesta, dátum, SharePoint URL) — dokument samotný
  zostáva v SharePointe (systém záznamu). Vhodné úložisko: MongoDB ([ADR-0004](0004-mssql-mongo-dual.md)).
- Realizuje sa ako samostatný modul podľa ADR-0017, keď vznikne konkrétna potreba.

### 7. Prístup obchodného partnera — Entra B2B guest invite

- Jeden partner zatiaľ — rieši sa **hosťovským pozvaním** do existujúceho Entra tenantu, žiadna
  zmena kódu. JIT provisioning ([ADR-0018](0018-user-administration.md)) beží nezmenene,
  hosťovský účet má tiež stabilné `oid`.
- **Rola: zatiaľ každý prihlásený (vrátane partnera) = `SuperAdmin`** — vedomé rozhodnutie pre
  malý dôveryhodný okruh (zakladatelia + jeden partner). Granulárne role ostávajú odložené
  ([ADR-0018](0018-user-administration.md)) — teraz nie sú potrebné.

### 8. Distribúcia — dôraz na mobil príde neskôr

- Desktop klient je prvý technicky (Core administrácia); marketingový/distribučný dôraz na
  sťahovanie **mobilnej appky** (ADR-0016) sa bude tlačiť až neskôr smerom k partnerom/bežným
  používateľom.

### 9. Finálne čistenie dokumentácie (na konci rollout-u, nie teraz)

- Pred prvým vydaním s desktop klientom: CHANGELOG a docs sa upracú do **jedného čistého
  záznamu** k prvej verzii — bez historických medzikrokov (rovnaký prístup ako pri exporte
  platformy `1.0.0`). Vykoná sa na konci fázovaného plánu, nie touto ADR.

## Dôsledky

### Pozitívne

- Menšia plocha útoku (žiadny prehliadač); UX zodpovedá zámeru (nainštalovaný, dôveryhodný klient).
- Jeden hardenený API vstup (`Kyberware.Api`) namiesto dvoch hostiteľov s rôznymi auth modelmi.
- Klient a jadro sa môžu vyvíjať a vydávať nezávisle — žiadne zbytočné redistribúcie.
- Offline čítanie rieši reálnu potrebu („nech práca nestojí") bez rizika konfliktov zápisu.

### Negatívne / riziká

- MAUI Blazor Hybrid vyžaduje nové vývojárske tooling (MAUI workload) — vyššia vstupná bariéra
  než web projekt.
- Distribúcia/aktualizácia inštalovanej appky na N strojoch je prevádzkovo náročnejšia než jeden
  webový deployment.
- Lokálna cache je nové miesto s dátami „at rest" na zariadení — vyžaduje šifrovanie a disciplínu
  purge-ovania.

## Alternatívy

- **Ponechať `Kyberware.Web` ako čistý API host bez browser SPA** — zamietnuté, konsolidácia na
  jeden `Kyberware.Api` je jednoduchšia (jeden auth model, jeden deployment).
- **Avalonia namiesto MAUI Blazor Hybrid** — zamietnuté, MAUI Blazor Hybrid recykluje existujúce
  Razor komponenty, Avalonia by vyžadovala prepis od nuly.
- **Verzia klienta 1:1 s jadrom** — zamietnuté (bod 4) — nezávislý rollout klienta na N strojoch
  by vynucoval zbytočné redistribúcie pri každom patchi jadra.
- **Offline zápis s frontou zmien od začiatku** — zamietnuté pre v1, zbytočná zložitosť
  (konflikty, idempotencia) bez konkrétneho workflowu, ktorý by to vyžadoval.
- **SharePoint cez server-side On-Behalf-Of proxy** — zamietnuté pre scenár čistého prezerania;
  delegovaný token už rieši viditeľnosť, server by nepridal žiadnu ochranu navyše.
