# ADR-0003: Bulma 1.0 ako CSS framework

* **Status:** supersedované [ADR-0007](0007-no-css-framework.md)
* **Dátum:** 2026-04-29

!!! warning "Rozhodnutie už neplatí"
    Toto ADR bolo nahradené [ADR-0007: Bez CSS frameworku — vlastné CSS](0007-no-css-framework.md).
    Bulma bola z projektu odstránená v pre-alpha verzii (`1.0.0-pre-alpha`). Dokument ostáva
    ako historický záznam.

## Kontext

Pre admin SPA potrebujeme CSS framework, ktorý:

- nezávisí od konkrétneho JS frameworku (Bootstrap má jQuery / Bootstrap-JS, Material-UI je len pre React),
- má **moderný vzhľad**, dobre vyzerajúce komponenty (formuláre, tabuľky, navbar, hero, notifications),
- je **ľahký** a nepridáva runtime overhead k WASM bundlu,
- má slušnú dokumentáciu a komunitu.

## Rozhodnutie

Použijeme **Bulma 1.0.4** distribuovanú cez **libman** do `wwwroot/lib/bulma/` v projekte `Kyberware.Web.Client`.

## Dôsledky

### Pozitívne

- **Žiadny JavaScript** — Bulma je čistý CSS. Pasuje k Blazor WASM, kde JS interop minimalizujeme.
- **Bohaté CSS triedy** — `is-primary`, `is-light`, `columns is-multiline`, `tag`, `notification` a podobne.
- **Responsive grid** out of the box (`columns is-multiline`, `column is-one-third`).
- Verzia 1.x prešla do **CSS variables** — ľahká customizácia.
- **libman** zaisťuje deterministickú verziu v repu.

### Negatívne

- Menej hotových **komponent knižníc** ako Bootstrap (napr. dropdown s autocomplete musíme spraviť sami).
- Burger toggle v navbar vyžaduje **JS interakciu** — riešime cez Blazor `@onclick` handler (žiaden raw JS).

### Riziká

- Žiaden — ak by Bulma stagnovala, prechod na iný CSS framework je lokálny problém v `Kyberware.Web.Client`.

## Alternatívy

- **Bootstrap 5** — viac komponent, ale potrebuje vlastný JS bundle a má tendenciu sa „nakrytovat" vzhľadom na konkrétne komponenty. Default look-and-feel je príliš identifikovateľný.
- **Tailwind CSS** — utility-first prístup. Vyžaduje build krok (PostCSS / `tailwindcss` CLI), čo komplikuje pipeline. Pre Razor komponenty by sme stratili IntelliSense pre triedy.
- **Material UI / MudBlazor** — pekné, ale výrazne väčšie a opinionated v render strategy. MudBlazor používa vlastný JS layer.
- **Žiaden framework, vlastné CSS** — nezvládneme udržať konzistentnosť na rastúcom admin paneli.
