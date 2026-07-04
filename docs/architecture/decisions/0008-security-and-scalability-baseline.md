# ADR-0008: Bezpečnostný a škálovací základ od pre-alpha

* **Status:** prijaté
* **Dátum:** 2026-06-21
* **Autor:** MAGØRS, organisation.

## Kontext

Od tejto fázy (pre-alpha) má byť Kyberware navrhovaný tak, aby **nebol ľahko zraniteľný
ani „hacknuteľný"** a aby uniesol cieľovú mierku **1 000 000 registrovaných používateľov**
(rádovo stovky až tisíce súčasných). Cieľové prostredie ostáva **standalone Windows Server
+ IIS** (viď [ADR-0005](0005-iis-windows-server-2019.md)) — žiadny cloud ani Kubernetes —
takže opatrenia musia sedieť na tento model (žiadne cloud-WAF, žiadne k8s network policies),
postavené na tom, čo ponúka ASP.NET Core, IIS a MS SQL/MongoDB.

Bezpečnosť aj výkon sú lacnejšie zaviesť teraz než dorábať neskôr, preto ich robíme ako
**priebežnú disciplínu**, nie jednorazovú úlohu.

## Rozhodnutie

### 1. Bezpečnosť — „secure by default", defense in depth

| Vrstva | Štandard |
| --- | --- |
| **Vstupy / injection** | FluentValidation na každom verejnom vstupe; EF Core len parametrizované dotazy; MongoDB len typové filtre — **zákaz `$where` / server-side JS**. |
| **AuthN/AuthZ** | **Default-deny**: nové endpointy sú chránené (`[Authorize]` / policy), anonymné len explicitne (health). Entra SSO ([ADR-0006](0006-microsoft-entra-sso.md)) sa zapne pred prvým „ostrým" endpointom. |
| **HTTP hardening** | Bezpečnostné hlavičky (CSP, X-Content-Type-Options `nosniff`, X-Frame-Options `DENY`, Referrer-Policy, Permissions-Policy, HSTS) + **rate limiting** (built-in `RateLimiter`). Zdieľané cez `Kyberware.Hosting`. |
| **Transport** | HTTPS redirect + HSTS (mimo dev); na IIS vypnúť staré TLS verzie/ciphers. |
| **Tajomstvá** | Connection stringy a Entra secrety **mimo zdrojákov** — `kyberware.Local.json` (git-ignored) / ENV; na serveri ideálne DPAPI/encrypted config. |
| **Chyby / audit** | Žiadny únik stack trace / internals navonok (ProblemDetails). Bezpečnostne významné udalosti (auth zlyhania, rate-limit) sa logujú (Serilog). |
| **Závislosti** | **NuGet audit** zapnutý pri `restore` (blokuje build); `dotnet list package --vulnerable` ako brána v `scripts/run-tests.ps1`. |
| **Statická analýza** | `AnalysisModeSecurity=All` → pravidlá kategórie *Security* (CA3xxx/CA5xxx) sú **error** (cez `TreatWarningsAsErrors`). |

### 2. Audit (security) testy

Bezpečnostné invarianty sa **vynucujú automatizovanými testami** (xUnit). Začíname na úrovni
hardening middleware cez `TestServer` (bez bootovania celej app / bez Dockeru):

- odpovede obsahujú povinné security headers a neobsahujú zakázané (napr. `Server`),
- rate limiter po prekročení limitu vráti **429**,
- (po zapnutí auth) chránený endpoint bez tokenu → **401/403**,
- chybová odpoveď neunikne internals.

Audit testy sú súčasťou **Definition of Done**: každá nová funkcionalita s bezpečnostným
dosahom musí mať pokrývajúci audit test.

### 3. Škálovanie na 1M registrovaných (jeden server)

Cieľ je **efektivita jedného servera**, nie horizontálne škálovanie. Štandardy:

- **async all-the-way** (žiadne blokujúce `.Result`/`.Wait()`),
- **stránkovanie** povinné pre kolekcie (žiadne neohraničené `ToList`),
- **indexy** pre každý dotazovaný stĺpec/pole (MS SQL aj Mongo); žiadne **N+1** (projekcie, `AsNoTracking` pre read),
- **connection pooling** (default EF/Mongo) a krátke transakcie,
- **caching** kde dáva zmysel (`OutputCache` / in-memory) pre čítania.

### 4. Performance testy — neskôr

Záťažové testy (NBomber/k6) a hot-path benchmarky (BenchmarkDotNet) zavedieme, **až keď
budú prvé reálne endpointy**. Tento ADR ich len rezervuje ako budúci krok; dizajnové
princípy z bodu 3 platia už teraz.

## Dôsledky

### Pozitívne
- Bezpečnosť a výkon sú zabudované od začiatku, nie dolepené.
- Zdieľaný `Kyberware.Hosting` → jedno miesto pravdy pre hardening oboch hostiteľov.
- Audit testy chytia regresie (chýbajúca hlavička, vypadnutý rate-limit) v CI.

### Negatívne
- Mierne vyššia réžia pri pridávaní endpointov (treba validáciu, authz, test).
- Security analyzéry ako error môžu občas vyžiadať explicitné potlačenie s odôvodnením.

### Riziká
- **1M súčasných** (nie registrovaných) by jeden server neuniesol — to je v napätí s
  ADR-0005; ak by taká požiadavka prišla, vyžiada si nové ADR (scale-out), ktoré by
  ADR-0005 čiastočne supersedovalo.

## Alternatívy

- **Riešiť bezpečnosť až pred produkciou** — drahšie a rizikovejšie; zamietnuté.
- **Externé WAF / cloud bezpečnostné služby** — mimo modelu standalone Windows Server.
- **Hardening duplikovať v každom hostiteľovi** — namiesto toho zdieľaný `Kyberware.Hosting`.
