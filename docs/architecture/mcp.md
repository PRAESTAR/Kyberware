# MCP — Master Control Program

> *„Riadiace bezpečnostné jadro nad celým systémom."*

**MCP** je vlastný bezpečnostný monitoring Kyberware — sleduje anomálie, píše chyby a vie
**zablokovať priame zásahy**. Inšpirácia je MCP z Tronu: centrálne jadro, ktoré „vidí" celý systém.
Rozhodnutie: [ADR-0014](decisions/0014-mcp-master-control-program.md).

!!! success "Stav — F1–F5 implementované (Passive)"
    Jadro `Kyberware.Core` + edge seam je hotové a votkané v hostiteľovi (`Kyberware.Api`); default beží v
    `Passive` (pozoruje, deteguje known-bad + honeypoty/canary, vedie baseline a **odporúča**
    throttle/block — žiadne zasahovanie). Reverzibilné odpovede sa **aplikujú len v `Active`**;
    **nezvratné (lockdown) nikdy automaticky** — len cez human-in-the-loop. Stav cez
    `GET /api/v1/admin/mcp`; **ovládanie cez control plane** (master heslo, mimo SSO). Ďalší krok:
    ML.NET model (keď budú dáta).

## Prečo „v jadre" a nie modul

MCP **nie je** `AddSentinel()`, ktorý sa dá vynechať. **Vlastní seamy, cez ktoré aj tak prechádza
všetko** — preto pôsobí „nad celým systémom" bez toho, aby bol externý pozorovateľ:

| Vrstva | Seam | Čo vidí |
| --- | --- | --- |
| HTTP edge | middleware v `Kyberware.Hosting` | každý request/response |
| Application | pipeline behavior okolo use-case | každý príkaz / dotaz (nedá sa obísť) |
| Dáta | EF Core + MongoDB interceptory | každé čítanie / zápis |
| Kontext | `KyberwareExecutionContext` (AsyncLocal) | *kto / čo / odkiaľ* v celom volaní |

MCP je **vždy zapojené v kompozičnom koreni** — prepína sa **len configom**, nie skladaním projektu.
**Domain ostáva čistá** (žiadna závislosť na MCP) — MCP ju obchádza cez application a dátové seamy.

```mermaid
flowchart TB
    subgraph KW["Kyberware (hostiteľ)"]
        direction TB
        Edge["HTTP edge<br/>Kyberware.Hosting middleware"]
        App["Application<br/>pipeline behavior"]
        Dom["Domain<br/>čistá — bez závislosti"]
        Data["Dáta<br/>EF Core / MongoDB interceptory"]
        Edge --> App --> Dom --> Data
    end
    MCP{{"MCP — riadiace jadro<br/>Off · Passive · Active"}}
    Edge -. seam .-> MCP
    App -. seam .-> MCP
    Data -. seam .-> MCP
```

## Vrstvy obrany (čo robí, keď je `Active`)

1. **Senzory** — telemetria z edge/app/dát, auth eventy, rate-limit, EventLog → append-only audit
   v MongoDB.
2. **Detekčné jadro** — *pravidlá* (known-bad signatúry, brute-force, masívny export = exfiltrácia),
   *štatistické baseliny* (z-score, EWMA per user/IP/endpoint), *ML.NET* behaviorálne anomálie
   (pure-managed → beží aj na Windows Serveri 2019).
3. **Rozhodovací engine** — risk scoring + stavová eskalácia: `observe → warn → throttle → block → lockdown`.
4. **Aktívna odpoveď** — *mäkká*: throttle, step-up auth (re-login/MFA); *tvrdá*: IP/účet block,
   read-only / kill-switch.
5. **Proaktívne** — honeypot endpointy, canary tokens, integrity self-check (hashe binárok/configu).

```mermaid
flowchart LR
    S["Senzory<br/>edge · auth · dáta · rate-limit"] --> Z["Zbernica<br/>MongoDB append-only"]
    Z --> D{"Detekčné jadro<br/>pravidlá · štatistika · ML.NET"}
    D --> R["Rozhodovací engine<br/>risk scoring + eskalácia"]
    R --> A["Aktívna odpoveď<br/>throttle → block → lockdown"]
    R -. nezvratné akcie .-> H["Human-in-the-loop"]
```

## Prepínač — režimy a prvotná inštalácia

| Režim | Správanie |
| --- | --- |
| `Off` | no-op pass-through — **nulová réžia** |
| `Passive` | len pozoruje a loguje (dry-run) — **odporúčaný default pri inštalácii** |
| `Active` | enforce — blokuje |

Režim žije v **DB `Settings`** (DB-driven, runtime prepnuteľné; ADR-0013) **aj** v `kyberware.json`
(seed/fallback) a **ponúka sa pri prvotnej inštalácii**.

```json title="kyberware.json (seed/fallback)"
{
  "Mcp": {
    "Mode": "Passive",
    "FailMode": "Open"
  }
}
```

## Ovládanie MCP — mimo SSO, jedno master heslo

Control plane MCP je **zámerne mimo Entra SSO** ([ADR-0006](decisions/0006-microsoft-entra-sso.md)):
strážca nesmie závisieť od stráženého a musí fungovať aj keď je IdP dole či kompromitovaný. Prístup
riadi **jedno fixné master heslo** (break-glass / root) — žiadne SSO, žiadne user účty.

!!! danger "Heslo sa nikdy neukladá v plaintexte ani v zdrojáku"
    Ukladá sa len **sealed verifier** (memory-hard KDF, napr. **Argon2id**, cez `Kyberware.Security`
    — crypto-agilné, [ADR-0009](decisions/0009-post-quantum-readiness.md)). Samotná hodnota sa zadá
    **pri inštalácii** do `kyberware.Local.json` (git-ignored) / ENV. „Hardkódovo jedno heslo" =
    jeden fixný master credential, **nie** plaintext literál v kóde
    ([secure-by-default](decisions/0008-security-and-scalability-baseline.md)).

### Implementované (control plane)

Endpointy `/api/v1/admin/mcp/control/*` sú **mimo SSO** a vyžadujú master heslo v hlavičke
`X-Mcp-Master` (overené **Argon2id** cez `Kyberware.Security` proti `Mcp:Control:Verifier`). Sú
**vyňaté z MCP edge seamu** (aby sa dal lockdown zrušiť); ak verifier nie je nastavený, control plane
je **vypnutý**.

!!! warning "Strop súbežnosti — Argon2id na anonymnom endpointe"
    Overenie master hesla je zámerne **memory-hard** (Argon2id, 64 MB na jeden výpočet) a endpoint je
    anonymný. Bez stropu **súbežnosti** by distribuovaný útok (veľa IP × zlé heslo) vyrobil desiatky
    GB alokácií a zhodil proces — globálny per-IP rate limiter proti tomu nepomôže, ten ohraničuje len
    rýchlosť jednej adresy. Preto je skupina priviazaná na politiku
    `RateLimitingExtensions.McpControlPolicy` (concurrency limiter: 2 súbežné overenia + krátka fronta,
    aby break-glass zásah operátora nedostal 429 len preto, že útočník drží sloty). Kryté audit testom
    `McpControlPlaneRateLimitTests` — `RequireRateLimiting` bez `UseRateLimiter` totiž **ticho nič
    nevynúti** (na rozdiel od authorization, ktoré vyhodí výnimku), takže odstránenie politiky by inak
    prešlo bez povšimnutia.

| Endpoint | Účel |
| --- | --- |
| `GET /api/v1/admin/mcp/control/status` | efektívny režim + override + stav lockdownu |
| `POST /api/v1/admin/mcp/control/mode` `{ "mode": "Active" }` | beh-time prepnúť režim (override configu) |
| `POST /api/v1/admin/mcp/control/lockdown` `{ "enabled": true }` | **human-in-the-loop** — zapnúť/zrušiť lockdown |

Lockdown (`IMcpControlState.IsLockedDown`) → jadro **blokuje všetko** (403) okrem control plane a health.

**Vygenerovanie verifiera** (jednorazovo; hodnotu daj do `kyberware.Local.json`/ENV, nikdy do gitu):

```csharp
var verifier = new Argon2idPasswordHasher().Hash("zvolené-master-heslo");
// → "$argon2id$v=19$m=65536,t=3,p=1$...": vlož do Mcp:Control:Verifier
```

## Poistky — lekcia z Red Queen

Red Queen (Umbrella) zlyhala filozoficky: uprednostnila *containment* nad ľuďmi. Náš ekvivalent
katastrofy je **self-DoS** — falošný poplach zamkne legitímnych userov alebo celý systém. Preto:

- **Dry-run najprv** (default `Passive`).
- **Human-in-the-loop pre nezvratné akcie** — MCP *navrhne* lockdown, človek potvrdí.
- **Fail-open + hlučný alert** ako default (konfigurovateľne `fail-closed` pre paranoidný režim).
- **Allow-list + circuit breaker** proti kaskáde blokov.
- **Žiadne PII v logoch MCP** (GDPR, ADR-0011); integrita auditu cez hash-chain + ML-DSA podpis.

## Výkon na hot pathe {: #vykon-na-hot-pathe }

Edge seam beží na **každom** requeste, kým MCP nie je `Off`. Pri cieli 1M registrovaných používateľov
na jednom serveri (ADR-0008) je preto hot path písaný tak, aby na request nepridával ani alokáciu
navyše, ani zdieľaný zámok. Merané cez `tests/Kyberware.Benchmarks` (`McpHotPathBenchmarks`,
BenchmarkDotNet + `MemoryDiagnoser`):

| Operácia (raz na request) | Pred | Po |
| --- | ---: | ---: |
| `McpSubjectKey.From` (pseudonymizácia IP) | 652 ns / **304 B** | 516 ns / **56 B** |
| `InMemoryMcpStatus.RecordAsync` | 41 ns | **26 ns** |
| … to isté pod 64 vláknami | 19 697 ns | **9 530 ns** |
| `InMemoryMcpBaselineStore.GetAccumulatedRisk` | 83 ns / **96 B** | 47 ns / **0 B** |
| `InMemoryMcpBaselineStore.Observe` | **174 561 ns** / 32 B | **54 ns** / 0 B |

Čo za tým je:

- **Baseline bol kvadratický.** `Observe` prechádzal a prepisoval celé okno pri každom príspevku
  (`List.RemoveAll` s uzáverom), takže cena rástla s tým, koľko rizika už subjekt nazbieral — presne
  vtedy, keď je pod útokom. Dnes je okno **front 1-sekundových bucketov** s priebežným súčtom:
  zápis aj čítanie sú amortizovane O(1) a bez alokácie.
- **Pamäť subjektu je ohraničená.** Edge seam pozoruje request **pred** rate limiterom (MCP musí
  vidieť aj zamietnutý traffic), takže bez agregácie by jedna IP pri 10k rps a 60 s okne držala
  státisíce položiek. Bucketing dáva strop `okno + 1` položiek na subjekt bez ohľadu na rýchlosť
  útoku. **Cena:** expirácia sa zaokrúhľuje na sekundu — bucket žije, kým jeho *koniec* nespadne
  z okna, takže riziko sa drží nanajvýš o sekundu dlhšie, **nikdy nie kratšie** (konzervatívny smer).
- **Status už neserializuje requesty.** `InMemoryMcpStatus` mal jeden zámok na *každom* zázname —
  pri miliónoch requestov serializačný bod celej aplikácie. Dnes sú počítadlá `Interlocked` a posledné
  signály ležia v ring bufferi s atomickým posunom indexu. Snímka pre dashboard je tým *best-effort*
  (pri súbežnom zápise môže byť najnovší slot rozpísaný) — pre diagnostiku postačuje a nikdy to nebol
  konzistentný bod v čase.
- **Pravidlá skenujú jedným prechodom.** `SuspiciousPathRule` robil 14 samostatných `Contains`
  skenov na request; dnes je to jeden vektorizovaný `SearchValues` prechod (SIMD) a konkrétna
  signatúra sa dohľadáva až pri zásahu — dôvod nálezu ostáva rovnaký. To isté `HoneypotRule` a `CanaryRule`.
- **Bez medzialokácií v middleware.** IP sa formátuje do zásobníka (`IPAddress.TryFormat`), hash ide
  cez `stackalloc`, bežné stavové kódy sú literály. `LoggerMcpAuditSink` používa zdrojovo generované
  `[LoggerMessage]` — žiadne `params object[]`, žiadne boxovanie enumu/int.

!!! warning "Zmena v logoch: bežný request je `Debug`, nie `Information`"
    Signál **bez nálezu** (riziko 0) sa loguje na úrovni `Debug`. Hostiteľ už jeden `Information`
    riadok na request píše cez `UseSerilogRequestLogging()`, takže MCP ten istý request logoval
    druhýkrát — dva synchrónne zápisy (console + rolling file) na request boli pri vysokej prevádzke
    dominantná cena celého seamu a druhý riadok nenesie informáciu navyše.
    **Bezpečnostne relevantné signály (riziko > 0) sa logujú naďalej.** Kto chce plnú stopu, zapne
    `Debug` pre `Kyberware.Core.Mcp`; nezávisle od logov drží posledné signály `IMcpStatus`
    (endpoint `/api/v1/admin/mcp`).

## Persona

MCP má jednotný **systémový hlas** v logoch a alertoch (úsečný: *„MCP: anomália A-417, relácia
derez."*), **stavy** (`bdie / pozoruje / zasahuje / spí`) a podpis v audite. Je to kozmetická vrstva
oddelená od bezpečnostnej podstaty — dáva tomu auru riadiaceho jadra.

## Fázovanie

| Fáza | Obsah | Stav |
| --- | --- | --- |
| **F1** | jadro + edge seam + audit event model + logger sink (Passive, nula vplyvu) | ✅ **hotové** |
| **F2** | rule engine (known-bad signatúry) + risk scoring + alerting (alert prah) | ✅ **hotové** |
| **F3** | štatistická baseline (akum. riziko/subjekt) + soft throttle (Active) | ✅ **hotové** |
| **F4** | behaviorálny detektor (seam pre ML.NET) + hard block + human-in-the-loop | ✅ **hotové** |
| **F5** | honeypots + canary tokens + integrity self-check + dashboard (status endpoint) | ✅ **hotové** |

## Čo je hotové (F1–F5)

Projekt **`Kyberware.Core`** (jadro, **nie modul**) obsahuje:

- **`McpMode`** (`Off / Passive / Active`) + **`McpOptions`** (sekcia `Mcp`: `Mode`, `FailMode`, `AlertThreshold`, `BaselineWindowSeconds`, `SoftActionThreshold`, `BlockThreshold`).
- **`IMcpGovernor`** + **`PassiveMcpGovernor`** — pozoruje, skóruje pravidlami, vedie baseline a eskaluje (throttle/block); v `Passive` **nikdy nezasahuje** (dry-run), v `Active` aplikuje reverzibilné akcie; `Off` = no-op.
- **`McpSignal`** (bez PII) + **`IMcpAuditSink`** / **`LoggerMcpAuditSink`** (Serilog). Úrovne:
  **Warning** pri riziku ≥ `AlertThreshold` (alert), **Information** pri nenulovom riziku pod prahom,
  **Debug** pri bežnom requeste bez nálezu (pozri [Výkon na hot pathe](#vykon-na-hot-pathe)).
- **`McpExecutionContext`** (AsyncLocal korelácia).
- **F2 rule engine** — `IMcpRule` + `McpRuleEngine` (agregácia rizika, strop 100) a known-bad pravidlá:
  `SuspiciousPathRule` (path traversal / scanner / secrets / SQLi / XSS), `ServerErrorRule` (5xx), `AuthProbeRule` (401/403).
- **F3 baseline + soft throttle** — `IMcpBaselineStore` / `InMemoryMcpBaselineStore` (per-subjekt
  **akumulované riziko** v rolling okne; subjekt = pseudonymný hash IP, krátka TTL, **nelogovaný**).
  Keď subjekt prekročí `SoftActionThreshold`, governor odporučí **throttle** (`McpAction.Throttle`);
  v `Active` ho aj aplikuje (429), v `Passive` len odporúča. `McpDecision` nesie `McpAction`.
  Store má **sweeper** (časovač, interval = okno, ohraničený na 30 s – 5 min), ktorý uvoľňuje
  subjekty s celým expirovaným oknom — inak by každá IP, ktorá raz spustila pravidlo (scanner,
  5xx, honeypot), držala záznam do reštartu procesu. Horná hranica pamäte je tak „počet unikátnych
  rizikových IP za jeden sweep interval"; tvrdý strop zámerne nemáme (zahadzovanie nových subjektov
  by útočníkovi umožnilo vypadnúť zo sledovania). Diagnostika: `TrackedSubjects`.
  Okno **jedného** subjektu je ohraničené agregáciou do 1-sekundových bucketov (pozri
  [Výkon na hot pathe](#vykon-na-hot-pathe)).
- **F4 behaviorálny detektor + hard block** — `IMcpBehavioralDetector` / `StatisticalBehavioralDetector`
  (eskalácia podľa akumulovaného rizika: `Allow` → `Throttle` ≥ `SoftActionThreshold` → `Block` ≥
  `BlockThreshold`). V `Active` sa **block** aplikuje ako **403** (reverzibilný, per-subjekt).
  **Human-in-the-loop:** `McpActionPolicy.RequiresHumanApproval` — **nezvratný `Lockdown` sa nikdy
  neaplikuje automaticky**; detektor naň ani neeskaluje (cap po `Block`).
- **F5 proaktívne + dashboard** — **honeypoty** (`HoneypotRule`, decoy cesty) a **canary tokeny**
  (`CanaryRule`) → maximálne riziko (100) pri zásahu; **integrity self-check** (`McpIntegrityMonitor`,
  opt-in `IntegrityEnabled` — periodický SHA-256 hash kritických súborov, zmena = alert); **dashboard**
  dáta cez `IMcpStatus` / `InMemoryMcpStatus` (počítadlá + posledné signály) a endpoint
  **`GET /api/v1/admin/mcp`** (za loginom).

**Edge seam** (`UseKyberwareMcp` v `Kyberware.Hosting`) je **dvojfázový**: pri `Off` sa **vôbec nepridá**
(nulová réžia); inak na vstupe pre-screen-uje baseline subjektu (v `Active` throttle → **429**, block → **403**)
a na výstupe pozoruje request (metóda, cesta, status — bez PII), vyhodnotí pravidlá, alertuje a aktualizuje
baseline. Zapojené v `Kyberware.Api` (jedinom API hostiteľovi, ADR-0019). Pokryté unit testami (pravidlá, engine, baseline,
detektor, governor/screen) a audit testami (Passive nemení odpoveď, `Off` no-op).

!!! note "ML.NET — zámerne odložené"
    `IMcpBehavioralDetector` je **seam pre ML.NET** behaviorálny model (pure-managed, beží na Server 2019).
    Skutočný ML.NET model **odkladáme**, kým nebude reálna prevádzka/dáta na tréning a kým sa samostatne
    nerozhodne o závislosti `Microsoft.ML` (váha balíka, NuGet audit). Dovtedy beží štatistický detektor.
