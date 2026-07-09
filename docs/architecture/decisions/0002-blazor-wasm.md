# ADR-0002: Blazor WebAssembly pre admin SPA

* **Status:** čiastočne supersedované [ADR-0019](0019-desktop-client-architecture.md)
* **Dátum:** 2026-04-29

!!! info "Čiastočne supersedované"
    Browser Blazor WebAssembly (`Kyberware.Web`/`Web.Client`) bol zrušený —
    [ADR-0019](0019-desktop-client-architecture.md) nahrádza ho natívnym desktop klientom
    (MAUI Blazor Hybrid). Dôvod „prečo Blazor" (typovosť, zdieľané DTO, C# naprieč vrstvami)
    nižšie **ostáva platný** — mení sa len spôsob doručenia (natívny Hybrid namiesto browser WASM).

## Kontext

Frontend platformy musí byť **moderný SPA** — bez postbackov, klientske routovanie, interaktívne komponenty pre administráciu, monitoring a konfiguráciu. Tím má silné C#/.NET zázemie a chce minimalizovať jazykovú fragmentáciu (TypeScript / JS).

## Rozhodnutie

Použijeme **Blazor WebAssembly** ako SPA framework, hostovaný v projekte `Kyberware.Web` cez `UseBlazorFrameworkFiles()`. SPA klient žije v samostatnom projekte `Kyberware.Web.Client`.

## Dôsledky

### Pozitívne

- **Full-stack C#** — žiadny TypeScript/JavaScript boilerplate.
- **Zdieľané DTO** medzi WASM klientom a serverom cez `Kyberware.Shared`. End-to-end typesafe — kompilátor zachytí breaking change.
- Klientske routovanie (`<Router>`) — rýchle prechody bez postbackov.
- **Razor komponenty** umožňujú znovupoužitie kódu medzi serverom (Razor Pages, ak by boli) a WASM-om.
- Štandardné .NET nástroje (Visual Studio, Rider, debugger) fungujú v prehliadači cez WebAssembly debugging.

### Negatívne

- **Veľkosť bundle** (~2-3 MB komprimovane pre prvý load). Pre admin nástroj prijateľné, pre verejný web by sme zvažovali Blazor Server alebo SSR.
- Pri prvom načítaní user vidí **bootstrap spinner** kým sa stiahne runtime.
- **AOT kompilácia** môže výrazne predĺžiť publish time (na produkcii zvážiť).
- Menší výber **UI knižníc** ako u React/Vue — pre pre-alpha admin nám stačí vlastné odľahčené CSS (viď [ADR-0007](0007-no-css-framework.md)).

### Riziká

- Knižnice tretích strán pre Blazor sa rozvíjajú pomalšie ako v JS ekosystéme.
- WASM nemôže priamo pristupovať k DB — všetko ide cez HTTP API. Pre admin je to napríklad **bezpečnostná výhoda**.

## Alternatívy

- **React 19 + Vite + TypeScript** — najväčšia komunita, ale jazyková fragmentácia, samostatný build pipeline, manuálne udržiavanie typov k API.
- **Vue 3 + Vite + TypeScript** — podobne ako React.
- **SvelteKit** — najmodernejší, ale menšia komunita a opäť TypeScript.
- **Blazor Server** — server-side rendering, ale vyžaduje persistentné WebSocket spojenie. Pre admin nástroj zbytočná réžia na serveri.
- **Blazor Web App s InteractiveAuto** — kombinuje SSR + WASM. Sofistikovanejšie, ale komplexnejší deployment a dva render kontexty.

Pure Blazor WASM je najbližšie k modernému SPA s jednotným C# stackom.
