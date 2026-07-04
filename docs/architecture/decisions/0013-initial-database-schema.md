# ADR-0013: Úvodná databázová schéma (verzia systému, DB-driven settings, multi-jazyčnosť)

* **Status:** prijaté
* **Dátum:** 2026-06-24
* **Autor:** MAGØRS, organisation.

## Kontext

Pri prvotnej inštalácii MS SQL potrebujeme deterministický základ: **vedieť verziu systému**
priamo v dátach, mať **runtime konfiguráciu** spravovateľnú bez redeployu, a **od začiatku rátať
s viacjazyčnosťou**. Projekt je EF Core Code-First (ADR-0004), takže init = migrácia + seed.

## Rozhodnutie

Úvodná migrácia **`InitialSchema`** vytvorí štyri systémové tabuľky:

- **`SystemInfo`** (singleton, `Id = 1`) — drží `AppVersion` + `SchemaVersion`. Verzia systému je
  čitateľná aplikáciou, nezávisle od interného `__EFMigrationsHistory`.
- **`Settings`** (key/value) — **DB-driven** runtime konfigurácia. **GA kód** (`Analytics:Ga4:*`)
  žije tu **aj** v JSON configu: DB je riadiaca, JSON seed/fallback (ADR-0012). Pri inicializácii **1:1**.
- **`Languages`** — podporované jazyky (PK = BCP-47 kód), seed `sk` (default) + `en`. Práve jeden
  default vynucuje filtrovaný unikátny index.
- **`LocalizedTexts`** — generické preklady UI textov (`ResourceKey` × `LanguageCode`, unikátne).

**Multi-jazyčnosť = hybrid:** generická `LocalizedText` pre UI/systémové texty hneď; pre budúce
**obsahové entity** vzor **entita + `*Translation`** (FK na entitu + jazyk) — silnejšia integrita.

Seed je **1:1 s defaultmi z `kyberware.json`** (názov `Kyberware`, default jazyk `sk`, GA4 vypnuté).
Migrácie generuje **design-time factory** + lokálny `dotnet-ef` tool (netreba bootovať hostiteľa).

## Dôsledky

### Pozitívne
- Verzia systému je súčasťou dát od prvého inštalu; runtime config spravovateľný z DB.
- Viacjazyčnosť pripravená od začiatku bez prepisovania schémy.

### Negatívne / pozn.
- `SystemInfo`/`Settings` seed je statický (EF `HasData`) — dynamické hodnoty (napr. reálny čas
  inštalácie, per-install identifikátor) doplní aplikácia pri prvom spustení, keď pribudne.

## Alternatívy
- **Verzia len v `__EFMigrationsHistory`** — interné, ťažko čitateľné aplikačne; zamietnuté.
- **Config len v JSON** — bez runtime správy z DB; preto hybrid (DB riadiaca + JSON seed).
- **i18n stĺpce per-jazyk / JSON v riadku** — neškáluje na N jazykov; zamietnuté v prospech hybridu.
