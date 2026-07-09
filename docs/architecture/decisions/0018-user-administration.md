# ADR-0018: Správa používateľov — JIT provisioning a „každý je SuperAdmin"

* **Status:** čiastočne supersedované [ADR-0019](0019-desktop-client-architecture.md)
* **Dátum:** 2026-07-03
* **Autor:** PRAESTAR

!!! info "Čiastočne supersedované"
    Rozhodnutie (tabuľka `Users`, JIT provisioning, zatiaľ každý = `SuperAdmin`) **ostáva platné**.
    Mechanizmus nižšie — hák na OIDC `OnTokenValidated` v `Kyberware.Web` a cesta
    `/api/admin/users` — je zrušený spolu s `Kyberware.Web`
    ([ADR-0019](0019-desktop-client-architecture.md)): JIT beží rovnako, ale na JWT Bearer
    `OnTokenValidated` v `Kyberware.Api`, endpoint je `/api/v1/admin/users`.

## Kontext

Entra SSO login gate existuje ([ADR-0010](0010-web-sso-oidc.md)), ale po prihlásení nevzniká
žiadny lokálny záznam — systém nevie, kto sú jeho používatelia, a nemá kam uložiť ich
preferencie (jazyk UI, téma deň/noc), ktoré potrebuje prvý modul (dashboard) aj interné UI.
Zároveň ide o **prvé osobné údaje v systéme** → povinnosti podľa [ADR-0011](0011-data-protection-gdpr.md).

## Rozhodnutie

- **Tabuľka `Users`** (prvá PII entita): interné `Id`, **`EntraObjectId`** (stabilná kotva identity,
  unikátny index — e-mail sa môže meniť), e-mail, meno, rola, `IsActive`, preferencie
  (`PreferredLanguage` → FK na `Languages`, `PreferredTheme` System/Light/Dark), časové pečiatky.
  Enumy sa ukladajú ako text (čitateľné pri manuálnej správe). `SchemaVersion` → **2**.
- **JIT provisioning**: pri OIDC `OnTokenValidated` sa používateľ založí / aktualizuje
  (`IUserProvisioningService` v Application, implementácia v Infrastructure). Entra je **zdroj
  pravdy** pre e-mail/meno. **Deaktivované konto login nedostane** (fail v evente).
- **Rola: zatiaľ každý prihlásený = `SuperAdmin`** (root — ovláda všetko). Vedomé rozhodnutie
  pre interný nástroj s malým počtom dôveryhodných používateľov; granulárne roly sa doplnia,
  keď pribudnú externí/ne-admin používatelia (nové ADR).
- **Admin API** `/api/admin/users` (diagnostická skupina — za loginom; v Development bez auth
  anonymne; v produkcii bez auth nemapované): stránkovaný zoznam (ADR-0008), aktivácia /
  deaktivácia, **tvrdý DELETE = GDPR právo na vymazanie**.
- **GDPR** ([RoPA §7.1](../../development/data-protection.md)): oprávnený záujem, retencia
  „počas prístupu + 30 dní po deaktivácii", **žiadne PII v logoch** (loguje sa len interné Id).

## Dôsledky

### Pozitívne
- Systém pozná svojich používateľov; preferencie (jazyk/téma) majú kam patriť → odblokovaný
  dashboard modul a interné UI.
- Deaktivácia funguje okamžite pri ďalšom logine; výmaz pokrýva právo na vymazanie.
- Identita kotvená na `oid` prežije zmenu e-mailu/mena v Entre.

### Negatívne / riziká
- „Každý je SuperAdmin" je prijateľné len pre interný okruh — **pred pustením ďalších
  používateľov treba roly** (vedomý dlh, zapísaný tu).
- JIT beží v login evente → výpadok DB znemožní login (fail-closed; health endpointy bežia ďalej).

## Alternatívy

- **Manuálne zakladanie používateľov** — zbytočná administratíva, riziko rozchodu s Entra. Zamietnuté.
- **Roly hneď teraz** — žiadny use-case (všetci interní = admini); predčasná zložitosť. Odložené.
- **Identita kotvená na e-mail** — e-mail sa v Entre mení (vydaj, premenovanie domény). Zamietnuté.
