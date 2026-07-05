# ADR-0014: MCP — Master Control Program (riadiace bezpečnostné jadro)

* **Status:** prijaté — **F1–F5 + control plane implementované** (jadro, edge seam, rules/baseline/detektor, honeypoty/integrity/dashboard, master heslo mimo SSO + lockdown; Passive default; ML.NET model odložený)
* **Dátum:** 2026-06-25
* **Autor:** MAGØRS, organisation.

## Kontext

Chceme **vlastný bezpečnostný monitoring nad celým systémom** — niečo, čo sleduje anomálie, píše
chyby a vie **zablokovať priame zásahy**. Inšpirácia: **MCP z Tronu** (Master Control Program) a
Red Queen z Umbrelly — centrálne riadiace jadro, ktoré „vidí" celý systém. Požiadavka je, aby to
**nebol bočný odstrániteľný modul, ale súčasť jadra**, s **prepínačom on/off** (aj pri prvotnej
inštalácii). Beží **on-prem** (žiadny cloud — [ADR-0005](0005-iis-windows-server-2019.md)).

## Rozhodnutie

Zavádzame **MCP (Master Control Program)** — riadiace bezpečnostné jadro **votkané do seamov každej
vrstvy**, nie samostatný modul:

- **HTTP edge** → middleware v `Kyberware.Hosting` (každý request),
- **Application** → pipeline behavior okolo *každého* príkazu/dotazu (nedá sa obísť),
- **Dáta** → EF Core a MongoDB interceptory (každé čítanie/zápis),
- **Ambientný kontext** → `KyberwareExecutionContext` (AsyncLocal) nesie *kto/čo/odkiaľ*.

MCP je **vždy zapojené v kompozičnom koreni** — prepína sa **len configom**, nie skladaním projektu.
**Domain ostáva čistá** (žiadna závislosť na MCP).

### Režimy (prepínač)
`Off` → no-op pass-through (nulová réžia) · `Passive` → len pozoruje a loguje (dry-run) ·
`Active` → enforce/blokuje. Režim žije v **DB `Settings`** (DB-driven, runtime; ADR-0013) **aj** v
`kyberware.json` (seed/fallback) a **ponúka sa pri prvotnej inštalácii**. Odporúčaný default pri
inštalácii: **`Passive`** (najprv sa učí, nič nezablokuje).

### Ovládanie MCP — mimo SSO, jedno master heslo
Control plane MCP je **zámerne mimo Entra SSO** ([ADR-0006](0006-microsoft-entra-sso.md)): strážca
nesmie závisieť od stráženého a musí fungovať aj keď je IdP dole či kompromitovaný. Prístup riadi
**jedno fixné master heslo** (break-glass / root).

> [!IMPORTANT]
> Heslo sa **nikdy neukladá v plaintexte ani v zdrojáku**. Ukladá sa len **sealed verifier**
> (memory-hard KDF, napr. **Argon2id**, cez `Kyberware.Security` — crypto-agilné,
> [ADR-0009](0009-post-quantum-readiness.md)). Samotná hodnota sa zadáva pri inštalácii do
> `kyberware.Local.json` (git-ignored) / ENV — v súlade so [secure-by-default](0008-security-and-scalability-baseline.md).
> „Hardkódovo jedno heslo" = jeden fixný master credential (žiadne SSO, žiadne user účty), **nie**
> plaintext literál v kóde.

### Poistky (lekcia z Red Queen)
Red Queen zlyhala filozoficky — uprednostnila *containment* nad ľuďmi. Náš ekvivalent katastrofy je
**self-DoS** (falošný poplach zamkne legitímnych userov). Preto: **dry-run najprv**, **human-in-the-loop
pre nezvratné akcie**, **fail-open + hlučný alert** ako default (konfigurovateľne fail-closed),
allow-list a circuit breaker. **Žiadne PII v logoch MCP** (GDPR, ADR-0011). Integrita auditu cez
`Kyberware.Security` (hash-chain + ML-DSA podpis) — strážca sa nesmie stať únikom.

## Dôsledky

### Pozitívne
- Pôsobí „nad celým systémom", lebo **vlastní jeho stykové body** — nie externý pozorovateľ.
- Secure-by-default, prepínateľné, on-prem, GDPR-súladné.

### Negatívne / riziká
- Seamy musia mať **near-zero réžiu keď `Off`** a lacné keď `Passive` (async, mimo hot-path).
- MCP je sám attack surface → izolovaný, tamper-evident audit, fail-safe limity.

## Alternatívy
- **Samostatný modul `Kyberware.Sentinel`** — odstrániteľný, nie „v jadre"; zamietnuté.
- **Ovládanie MCP cez SSO** — závislosť strážcu od stráženého; zamietnuté.
- **Plaintext / hardcoded heslo v kóde** — porušuje secure-by-default (žiadne tajomstvá v gite);
  zamietnuté v prospech sealed verifiera + `Local.json`/ENV.
