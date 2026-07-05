# ADR-0012: Google Analytics 4 — config/DB-driven a consent-gated

* **Status:** prijaté (príprava / groundwork)
* **Dátum:** 2026-06-24
* **Autor:** MAGØRS, organisation.

## Kontext

Chceme pripojiť **Google Analytics 4 (GA4)**. Technicky je to „len" vloženie `gtag` skriptu
do webu, ale **hardcodovať Measurement ID do `index.html` je anti-pattern** pre platformu,
ktorá je už **config-managed** (`kyberware.json` + typed `KyberwareOptions`). Zároveň GA4 = osobné
údaje / tracking cookies → musí byť **consent-gated** (GDPR — viď ADR-0011, ochrana osobných údajov).

> ⚠️ Web je teraz **blank (SPA vypnutá)** — reálne vkladanie snippetu nemá kam ísť. Toto ADR
> rieši **prípravu (groundwork)**; injekcia snippetu + cookie consent banner prídu s UI.

## Rozhodnutie

- **Nastavenia GA4 sú v configu** (`Analytics:Ga4: { Enabled, MeasurementId }`), nie v HTML.
  Typovo cez `KyberwareOptions.Analytics.Ga4`. **Default `Enabled = false`** (privacy by default).
- **Neskôr DB-driven:** keď bude admin UI, presunieme správu do DB (zapnutie/MeasurementId/per-tenant
  za behu bez deployu). Config ostane fallback/seed. Abstrakcia od začiatku, aby to bola výmena
  zdroja, nie prepis.
- **Server injektuje** GA4 snippet do SPA **za behu** (nie staticky v HTML) — iba ak `Enabled`.
- **Consent-gated:** GA4 sa **načíta až po súhlase** používateľa (cookie consent). Bez súhlasu
  žiadne tracking cookies. Súhlas sa zaznamenáva (ADR-0011 §6).

## Dôsledky

### Pozitívne
- Zapnutie/zmena GA4 = **config (neskôr DB)**, nie prepis kódu/HTML; ľahko per-prostredie.
- GDPR-súladné od začiatku (consent-gated, default off).

### Negatívne / pozn.
- Reálna funkčnosť (snippet + consent banner) je až s UI — teraz len typed config + ADR + docs.

### Riziká
- Zabudnutý consent gate = GDPR problém. Preto je consent **invariant** v guidelines (ADR-0011),
  nie voľba pri implementácii UI.

## Alternatívy
- **Hardcoded `gtag` v `index.html`** — neflexibilné, ťažko per-prostredie, riziko bez consentu; zamietnuté.
- **Server-side GTM / Measurement Protocol** — silnejšie (first-party, menej cookie závislé), ale
  ťažšie; zvážime ako budúce ADR, ak bude treba.
