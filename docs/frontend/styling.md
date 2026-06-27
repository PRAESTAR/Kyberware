# Štýly — vlastný CSS systém

Projekt **nepoužíva žiadny externý CSS framework** (pozri [ADR-0007](../architecture/decisions/0007-no-css-framework.md)).
Všetky štýly sú v jedinom súbore `wwwroot/css/app.css` a používajú vlastné triedy s prefixom **`kw-`**.

!!! info "Vlastný CSS systém"
    Bulma bola odstránená ešte v pre-alpha (`1.0.0-pre-alpha`). Štýlový systém je zámerne minimálny —
    rozširuje sa podľa potreby spolu s admin UI.

## Linknutie v index.html

```html title="wwwroot/index.html"
<link rel="stylesheet" href="css/app.css" />
<link href="Kyberware.Web.Client.styles.css" rel="stylesheet" />
```

- `app.css` — celý vlastný štýlový systém (design tokeny + komponenty).
- `Kyberware.Web.Client.styles.css` — automaticky vygenerované scoped CSS z `*.razor.css` súborov
  (zatiaľ prázdne — žiadny komponent scoped CSS nepoužíva).

Žiadny `libman.json` ani `wwwroot/lib/` projekt nemá.

## Design tokeny

Farby, rádiusy a medzery sú CSS premenné v `:root` (prefix `--kw-`):

```css title="wwwroot/css/app.css"
:root {
    --kw-primary: #1f6feb;
    --kw-dark: #1b2330;
    --kw-text: #1f2933;
    --kw-muted: #6b7280;
    --kw-border: #e3e7ec;
    --kw-radius: 8px;
    /* … warning / danger / success / info varianty … */
}
```

Zmenou premennej prefarbíš všetky komponenty, ktoré ju používajú (napr. `--kw-primary`
ovplyvní `kw-btn--primary`, `kw-hero--primary`, focus ring inputu a progress bar).

## Triedy komponentov

| Použitie | Trieda(y) |
| --- | --- |
| Navbar | `kw-nav`, `kw-nav__inner`, `kw-nav__brand`, `kw-nav__logo`, `kw-nav__burger`, `kw-nav__menu`, `kw-nav__link` (`is-active`), `kw-nav__user` |
| Hero / banner | `kw-hero`, `kw-hero--primary`, `kw-hero--warning`, `kw-hero__title`, `kw-hero__subtitle` |
| Grid + karty | `kw-grid`, `kw-card`, `kw-card__title`, `kw-card__subtitle` |
| Tabuľka | `kw-table-wrap`, `kw-table` |
| Alert / notifikácia | `kw-alert`, `kw-alert--info\|--warning\|--danger\|--success`, `kw-alert__close` |
| Tlačidlo | `kw-btn`, `kw-btn--primary\|--light\|--link`, `kw-btn--small` |
| Štítok (tag) | `kw-tag`, `kw-tag--info\|--warning\|--light` |
| Formulár | `kw-field`, `kw-input` |
| Progress | `kw-progress` |
| Layout | `kw-container`, `kw-main`, `kw-footer` |
| Pomocné | `kw-muted`, `kw-text-center`, `kw-small`, `kw-mt`, `kw-mb` |

## Čo ešte rieši app.css

- **Flexbox layout** — sticky footer, full-height `main`.
- **Boot loader** (`.kw-bootstrap`) zobrazený pred načítaním WASM.
- **Blazor error UI** (`#blazor-error-ui`, `.blazor-error-boundary`).
- **Validation classes** (`valid.modified`, `invalid`, `validation-message`).

## Responsivita

- `kw-grid` používa `grid-template-columns: repeat(auto-fit, minmax(260px, 1fr))` — karty sa
  samé zalamujú podľa šírky.
- Navbar má pri šírke `≤ 768px` burger toggle (riadený Blazor `@onclick` handlerom, žiadny raw JS).

## Dark mode

Zatiaľ **nie je** implementovaný. Keďže farby sú CSS premenné, dark téma sa pridá ako
override `--kw-*` premenných pod `@media (prefers-color-scheme: dark)` alebo
`[data-theme="dark"]`. Plánuje sa ako samostatný Razor komponent v `Layout/`.

## Pravidlá pre dizajn

1. **Konzistencia** — každá stránka má max jeden hero a začína nadpisom `kw-hero__title`.
2. **Slovenský text v UI**, anglické názvy iba v technických tagoch (verzie, identifikátory).
3. **Zelená pre success, červená pre error, žltá pre warning** — `kw-alert--success\|--danger\|--warning`.
4. Nové vzory pridávaj ako `kw-` triedy do `app.css`; inline `style` len pre dynamické hodnoty z dát.
