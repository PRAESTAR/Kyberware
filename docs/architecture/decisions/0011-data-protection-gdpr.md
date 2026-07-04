# ADR-0011: Ochrana osobných údajov a GDPR baseline

* **Status:** prijaté
* **Dátum:** 2026-06-24
* **Autor:** MAGØRS, organisation.

## Kontext

Aplikácia musí **chrániť nás aj našich klientov** — od začiatku, nie dodatočne. Zatiaľ
**nespracúvame žiadne osobné údaje**, ale chceme mať zavedené **pravidlá, invarianty a
hygienu/výmaz dát** do budúcna, aby každá nová funkcionalita s osobnými údajmi vznikala
„privacy by design". Cieľ je súlad s **EÚ GDPR** (a SK zákon 18/2018 Z. z.).

## Rozhodnutie

Platí **privacy by design & by default**. Záväzné princípy a postupy sú v
[Vývoj → Ochrana osobných údajov](../../development/data-protection.md). Jadro:

### 1. Princípy (GDPR čl. 5)
Zákonnosť/transparentnosť, **minimalizácia údajov**, účelové obmedzenie, **obmedzenie uchovávania**
(retention), správnosť, **integrita a dôvernosť**, zodpovednosť.

### 2. Práva dotknutých osôb
Prístup, oprava, **výmaz („právo na zabudnutie")**, obmedzenie, prenosnosť, namietanie —
každá entita s osobnými údajmi musí mať návrh, ako tieto práva technicky naplniť (vrátane výmazu).

### 3. PII v kóde
- **Šifrovať citlivé osobné údaje** (cez `Kyberware.Security`, ADR-0009; crypto-agilné, PQC-ready).
- **Nikdy PII do logov** (Serilog) — maskovať; rovnaký princíp ako maskovanie configu v admin view.
- Prístup k osobným údajom za **default-deny** authz (ADR-0008); šifrovanie at-rest (SQL/Mongo).

### 4. Retention a data hygiena
- Každá kategória údajov má **retenčnú lehotu**; po nej **automatický výmaz/anonymizácia** (plánovaná úloha).
- Preferuj **hard-delete** alebo **anonymizáciu**; soft-delete len keď je dôvod a s vlastnou retenciou.

### 5. Súhlas (consent)
- Spracovanie na základe súhlasu (napr. **analytika / GA4**) je **consent-gated** — bez súhlasu
  žiadne tracking cookies; súhlas sa **zaznamenáva** (kedy, čo, verzia). Viď budúcu GA4 prípravu.

### 6. Procesory a tretie strany
- Externí spracovatelia (napr. Google pre GA4, Microsoft Entra pre login) → **DPA** a kontrola
  prenosov mimo EÚ. Vedieme **záznam o spracovateľských činnostiach (RoPA)**.

### 7. Bezpečnostný incident / breach
- Postup detekcie, kontajnmentu a **notifikácie do 72 h** dozornému úradu (a dotknutým osobám pri vysokom riziku).

## Dôsledky

### Pozitívne
- Súlad a dôvera klientov od začiatku; nové features s osobnými údajmi majú jasné mantinely.
- Technické invarianty (šifrovanie PII, žiadne PII v logoch, retention) sú vynútiteľné review/testami.

### Negatívne
- Mierne vyššia réžia pri návrhu funkcií s osobnými údajmi (retention, výmaz, súhlas).

### Riziká
- Dáta zatiaľ nemáme → pravidlá treba **reálne aplikovať**, keď príde prvý model s osobnými údajmi
  (riziko „papierového" súladu). Preto: pri prvej PII entite povinný **RoPA záznam + retention + výmaz + test**.

## Alternatívy
- **Riešiť GDPR až keď budú dáta** — drahšie, rizikové, ťažší retrofit; zamietnuté.
- **Outsourcovať všetko spracovanie** — nemení našu zodpovednosť ako prevádzkovateľa.
