# ADR-0007: Bez CSS frameworku — vlastné odľahčené CSS

* **Status:** prijaté
* **Dátum:** 2026-06-21
* **Supersedu-uje:** [ADR-0003](0003-bulma-css.md)

## Kontext

[ADR-0003](0003-bulma-css.md) zaviedlo Bulma 1.0.4 ako CSS framework pre admin SPA.
Pre **pre-alpha** verziu sme sa rozhodli framework odstrániť a postaviť vlastný,
minimálny štýlový systém. Dôvody:

- Admin UI je zatiaľ malé (pár stránok) — celý CSS framework je neúmerná závislosť.
- Chceme **plnú kontrolu** nad vzhľadom bez prepisovania frameworkových tried a `is-*` modifikátorov.
- Odpadá závislosť na **libman** a CDN distribúcii (`jsdelivr`), čím sa zjednoduší build aj repo.
- Vlastný systém s prefixom `kw-` je čitateľnejší a nemá „Bulma look".

## Rozhodnutie

Projekt **nepoužíva žiadny externý CSS framework**. Všetky štýly sú v jedinom súbore
`src/Kyberware.Web.Client/wwwroot/css/app.css` a používajú vlastné triedy s prefixom **`kw-`**.

- Žiadny `libman.json`, žiadny `wwwroot/lib/`.
- `index.html` linkuje iba `css/app.css` a automaticky generované scoped CSS.

## Dôsledky

### Pozitívne

- **Nulová externá závislosť** pre štýly — menší repo, jednoduchší build.
- **Plná kontrola** nad dizajnom; design tokeny ako CSS premenné (`--kw-*`) v `:root`.
- Menší a predvídateľný CSS payload (jeden súbor, ~11 KB).
- Konzistentné pomenovanie (`kw-nav`, `kw-card`, `kw-alert`, `kw-btn`, `kw-tag`, …).

### Negatívne

- Komponenty (dropdown, modal, tabs …) si musíme napísať sami, ak ich budeme potrebovať.
- Žiadny hotový responsive grid — riešime cez CSS Grid (`kw-grid`) a flexbox.

### Riziká

- Pri raste UI treba dbať na disciplínu, aby `app.css` neprerástol do neporiadku.
  Ak sa systém rozrastie, zvážime rozdelenie na viac súborov alebo (znovu)zavedenie
  utility-first prístupu (napr. Tailwind) — to by bolo nové ADR.

## Alternatívy

- **Ponechať Bulma** (ADR-0003) — pre malé pre-alpha UI zbytočná váha a cudzí vzhľad.
- **Tailwind CSS** — vyžaduje build krok (PostCSS), pre pre-alpha predčasné.
- **Iný hotový framework** (Bootstrap, MudBlazor) — opäť veľká závislosť a opinionated look.
