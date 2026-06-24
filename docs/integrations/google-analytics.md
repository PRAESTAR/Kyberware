# Google Analytics 4 (GA4)

Webová analytika cez GA4. Rozhodnutie: [ADR-0012](../architecture/decisions/0012-google-analytics-4.md).
**Config-driven** (neskôr DB-driven), **consent-gated** (GDPR / ADR-0011 — ochrana osobných údajov).

!!! warning "Stav — len príprava (groundwork)"
    Web je teraz **blank (SPA vypnutá)**, takže GA4 snippet sa reálne **ešte nevkladá**. Hotová je
    **typovaná konfigurácia** a rozhodnutie; injekcia skriptu + cookie consent banner prídu s UI.

## Konfigurácia

```json title="config/kyberware.json"
{
  "Analytics": {
    "Ga4": {
      "Enabled": false,
      "MeasurementId": ""
    }
  }
}
```

| Kľúč | Význam |
| --- | --- |
| `Analytics:Ga4:Enabled` | zapnutie GA4. **Default `false`** (privacy by default) |
| `Analytics:Ga4:MeasurementId` | `G-XXXXXXXXXX` (nie je tajomstvo, môže byť v gite) |

Typovo: `KyberwareOptions.Analytics.Ga4` (`Kyberware.Shared.Configuration`).

## Ako to bude fungovať (po zapnutí UI)

1. **Server** prečíta `Analytics:Ga4` a do SPA injektuje GA4 snippet **za behu** — iba ak `Enabled`.
2. **Consent-gated:** GA4 sa **načíta až po súhlase** používateľa (cookie consent banner). Bez
   súhlasu sa `gtag` **nenačíta** a nevzniknú tracking cookies. Súhlas sa zaznamenáva.
3. **DB-driven (neskôr):** správa `Enabled`/`MeasurementId` (aj per-tenant) cez admin UI za behu;
   config ostane seed/fallback.

## Pravidlá (povinné)

- **Default off** — žiadny tracking bez explicitného zapnutia.
- **Žiadny `gtag` natvrdo v `index.html`** — vždy cez config (server injekcia).
- **Consent je invariant**, nie voľba — bez súhlasu žiadne načítanie GA4 (ADR-0011 §6).
- GA4 = **procesor** (Google) → DPA + kontrola EÚ lokalizácie/uchovávania.
