# Architektúrne rozhodnutia (ADR)

**Architecture Decision Records** zachytávajú významné rozhodnutia s ich kontextom, dôsledkami a alternatívami. Každé ADR je samostatný číslovaný dokument. Raz prijaté ADR sa **nemení** — ak sa rozhodnutie neskôr zmení, vznikne nové ADR, ktoré pôvodné supersedu-uje.

## Šablóna

```markdown
# ADR-XXXX: Stručný titulok

* **Status:** návrh / prijaté / supersedované ADR-YYYY
* **Dátum:** YYYY-MM-DD
* **Autor:** meno

## Kontext
Aký problém / situáciu riešime?

## Rozhodnutie
Čo sme sa rozhodli urobiť?

## Dôsledky
- Pozitívne
- Negatívne
- Riziká

## Alternatívy
Čo sme zvažovali a prečo neuspeli?
```

## Zoznam ADR

| ID | Názov | Stav |
| --- | --- | --- |
| [ADR-0001](0001-net-10-platform.md) | .NET 10 ako runtime platforma | prijaté |
| [ADR-0002](0002-blazor-wasm.md) | Blazor WebAssembly pre admin SPA | čiastočne supersedované ADR-0019 |
| [ADR-0003](0003-bulma-css.md) | Bulma 1.0 ako CSS framework | supersedované ADR-0007 |
| [ADR-0004](0004-mssql-mongo-dual.md) | Dvojitá dátová vrstva: MS SQL + MongoDB | prijaté |
| [ADR-0005](0005-iis-windows-server-2019.md) | IIS na Windows Server 2019 ako hostiteľ | čiastočne supersedované ADR-0019 |
| [ADR-0006](0006-microsoft-entra-sso.md) | Microsoft Entra SSO | čiastočne supersedované ADR-0019 |
| [ADR-0007](0007-no-css-framework.md) | Bez CSS frameworku — vlastné CSS | prijaté |
| [ADR-0008](0008-security-and-scalability-baseline.md) | Bezpečnostný a škálovací základ od pre-alpha | prijaté |
| [ADR-0009](0009-post-quantum-readiness.md) | Post-quantum readiness (crypto-agilita) | prijaté |
| [ADR-0010](0010-web-sso-oidc.md) | Web SSO cez server-side OIDC (interaktívny login) | supersedované ADR-0019 |
| [ADR-0011](0011-data-protection-gdpr.md) | Ochrana osobných údajov a GDPR baseline | prijaté |
| [ADR-0012](0012-google-analytics-4.md) | Google Analytics 4 — config/DB-driven, consent-gated | prijaté |
| [ADR-0013](0013-initial-database-schema.md) | Úvodná DB schéma — verzia systému, settings, i18n | prijaté |
| [ADR-0014](0014-mcp-master-control-program.md) | MCP — riadiace bezpečnostné jadro | prijaté (F1–F5) |
| [ADR-0015](0015-ef-core-performance-baseline.md) | EF Core výkonový základ — pooling + NoTracking | prijaté |
| [ADR-0016](0016-api-versioning-mobile.md) | Verzovanie API + pripravenosť pre mobil (iOS/Android) | prijaté |
| [ADR-0017](0017-module-versioning.md) | Verziovanie — platforma, moduly a interné dimenzie | prijaté |
| [ADR-0018](0018-user-administration.md) | Správa používateľov — JIT provisioning, SuperAdmin | prijaté |
| [ADR-0019](0019-desktop-client-architecture.md) | Natívny desktop klient nahrádza browser web UI | prijaté |
| [ADR-0020](0020-client-auto-update-velopack.md) | Auto-update desktop klienta cez Velopack | prijaté |
| [ADR-0021](0021-openssf-scorecard-audit.md) | OpenSSF Scorecard — periodický audit hygieny repozitára | prijaté |
