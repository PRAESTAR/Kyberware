# Ochrana osobných údajov — guidelines (GDPR)

Záväzné pravidlá pre prácu s osobnými údajmi. Rozhodnutie: [ADR-0011](../architecture/decisions/0011-data-protection-gdpr.md).
**Privacy by design & by default.**

!!! note "Stav"
    Aplikácia **zatiaľ nespracúva žiadne osobné údaje**. Tieto guidelines platia **pre budúcnosť** —
    pri prvej entite s osobnými údajmi sú povinné (nie voliteľné).

## 1. Klasifikácia údajov

| Trieda | Príklad | Zaobchádzanie |
| --- | --- | --- |
| Verejné | názov produktu | bez obmedzení |
| Interné | konfigurácia, logy bez PII | default-deny prístup |
| **Osobné údaje (PII)** | meno, e-mail, IP, ID používateľa | šifrovať, retention, práva dotknutých osôb |
| **Osobitná kategória** | zdravie, biometria… | vyhnúť sa; ak nutné, výslovný súhlas + extra ochrana |

## 2. Princípy (GDPR čl. 5) — ako ich napĺňame

- **Minimalizácia:** zbieraj len to, čo účel naozaj potrebuje. Žiadne „pre istotu".
- **Účelové obmedzenie:** každý údaj má zdokumentovaný účel (RoPA, viď §7).
- **Obmedzenie uchovávania:** každá kategória má **retenčnú lehotu** (§4).
- **Integrita a dôvernosť:** šifrovanie at-rest + in-transit, default-deny prístup.
- **Zodpovednosť:** vieme preukázať súlad (RoPA, súhlasy, logy prístupu).

## 3. PII v kóde — invarianty

- **Šifruj citlivé osobné údaje** cez `Kyberware.Security` ([ADR-0009](../architecture/decisions/0009-post-quantum-readiness.md)) — crypto-agilné, PQC-ready. Kľúče mimo gitu (`kyberware.Local.json`/ENV/DPAPI).
- **Nikdy PII do logov.** Serilog správy/štruktúrované polia nesmú obsahovať e-maily, mená, tokeny, rodné čísla. Maskuj (rovnaký princíp ako maskovanie configu v admin view).
- **Default-deny prístup** k osobným údajom (ADR-0008); v DB obmedz stĺpce/projekcie na nutné.
- **EF Core / Mongo** len parametrizované/typové filtre (žiadny `$where`/JS) — aj proti úniku cez injection.
- **Pseudonymizácia/anonymizácia** kde sa dá (analytika, štatistiky nepotrebujú identitu).

## 4. Retention a pravidelná hygiena / výmaz

- **Každá kategória osobných údajov má retenčnú lehotu** (zdokumentovanú v RoPA). Po nej:
  **automatický výmaz alebo anonymizácia** plánovanou úlohou (napr. denný hygiene job).
- Preferuj **hard-delete** alebo **anonymizáciu**; soft-delete len s dôvodom a vlastnou retenciou.
- **Hygiene job (budúci):** cez `IDateTimeProvider` (testovateľný čas) prejde záznamy po lehote a
  vymaže/anonymizuje; každý beh **auditne zaloguje** počty (bez PII).
- **Zálohy** majú tiež retenciu; výmaz musí pokryť aj zálohy (alebo zdokumentovať dôvod oneskorenia).

| Kategória (príklad) | Lehota (návrh) | Akcia po lehote |
| --- | --- | --- |
| Audit/prístupové logy | 12–24 mesiacov | výmaz |
| Účet po deaktivácii | 30–90 dní | výmaz / anonymizácia |
| Analytické dáta | podľa súhlasu (GA4 default 2/14 mes.) | výmaz na strane procesora |

## 5. Práva dotknutých osôb

Pri každej PII entite musí byť návrh, ako technicky naplniť:

| Právo | Technické naplnenie |
| --- | --- |
| Prístup / prenosnosť | export údajov používateľa (strojovo čitateľný) |
| Oprava | editovateľnosť + audit zmeny |
| **Výmaz („zabudnutie")** | hard-delete/anonymizácia naprieč tabuľkami, Mongo aj zálohami |
| Obmedzenie / namietanie | flag „spracovanie pozastavené" |

## 6. Súhlas (consent)

- Spracovanie na základe súhlasu (najmä **analytika / GA4**) je **consent-gated** — bez súhlasu
  **žiadne tracking cookies / žiadne načítanie GA4**.
- Súhlas **zaznamenávaj** (kto/kedy/čo/verzia textu) a umožni **odvolanie** (rovnako ľahké ako udelenie).
- Nevyhnutné cookies (napr. session po logine) súhlas nepotrebujú; analytické/marketingové áno.

## 7. Záznam o spracovateľských činnostiach (RoPA) + procesori

- Vedieme **RoPA**: aké údaje, účel, právny základ, lehota, príjemcovia, prenosy mimo EÚ.
- **Procesori** (Google/GA4, Microsoft Entra) → **DPA** (zmluva o spracovaní) + kontrola EÚ lokalizácie/SCC.

### 7.1 RoPA — tabuľka `Users` (prvá PII entita, ADR-0018)

| Položka | Hodnota |
| --- | --- |
| Údaje | e-mail (UPN), zobrazované meno, Entra object id, časy loginov, preferencie UI |
| Účel | riadenie prístupu do interného systému, personalizácia UI (jazyk/téma) |
| Právny základ | oprávnený záujem prevádzkovateľa (čl. 6 ods. 1 písm. f) — interný IS |
| Zdroj | Microsoft Entra ID (JIT provisioning pri SSO logine) — Entra je zdroj pravdy |
| Príjemcovia | len interní administrátori (chránené admin API) |
| Prenos mimo EÚ | nie (Entra tenant v EÚ; lokálna DB na vlastnom serveri) |
| Retencia | počas trvania prístupu; po deaktivácii konta výmaz **do 30 dní** |
| Výmaz | tvrdý delete cez `DELETE /api/admin/users/{id}` (právo na vymazanie) |
| Zabezpečenie | žiadne PII v logoch (loguje sa len interné Id), prístup za SSO loginom |

## 8. Bezpečnostný incident (breach)

1. **Detekcia & kontajnment** (odpojiť, zmeniť kľúče/heslá).
2. **Posúdenie rizika** pre dotknuté osoby.
3. **Notifikácia do 72 h** dozornému úradu; dotknutým osobám pri vysokom riziku.
4. **Záznam** incidentu (čo, kedy, rozsah, opatrenia).

## 9. Checklist pre feature s osobnými údajmi

- [ ] Účel a **právny základ** (súhlas / zmluva / oprávnený záujem) zdokumentovaný (RoPA).
- [ ] **Minimalizácia** — len nevyhnutné polia.
- [ ] **Šifrovanie** citlivých údajov (`Kyberware.Security`), žiadne PII v logoch.
- [ ] **Retencia** + hygiene/výmaz job.
- [ ] **Práva** dotknutých osôb (export, oprava, výmaz) technicky pokryté.
- [ ] **Súhlas** (ak treba) + možnosť odvolania.
- [ ] **Audit testy** invariantov (žiadny PII leak, výmaz funguje) — súčasť DoD.
