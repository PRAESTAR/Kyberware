# ADR-0015: EF Core výkonový základ — DbContext pooling + NoTracking default

* **Status:** prijaté
* **Dátum:** 2026-06-25
* **Autor:** MAGØRS, organisation.

## Kontext

Cieľová záťaž je **~1000 súčasných používateľov, 1,5M registrovaných na jednom serveri**
([ADR-0008](0008-security-and-scalability-baseline.md)). EF Core je hlavná transakčná vrstva
([ADR-0004](0004-mssql-mongo-dual.md)). Výkonové defaulty chceme zaviesť **od začiatku**, kým je
dátová vrstva ešte prázdna a zmena je bezpečná.

## Rozhodnutie

V `AddKyberwareInfrastructure` registrujeme DbContext takto:

- **`AddDbContextPool<KyberwareDbContext>`** namiesto `AddDbContext` — **znovupoužitie inštancií**
  DbContextu znižuje alokácie a interný setup na každý request. DbContext drží len `DbContextOptions`
  (žiaden per-request stav), takže je bezpečné poolovať.
- **`QueryTrackingBehavior.NoTracking` ako default** — čítania nedržia change-tracker stav (menej
  pamäte, rýchlejšie). Platforma je **read-heavy** (konfigurácia, settings, jazyky, lookupy).
- `EnableRetryOnFailure(maxRetryCount: 5)` ostáva (transient odolnosť).

### Konvencia pre zápisy
Keďže default je NoTracking, **load-modify-save** vyžaduje explicitné sledovanie:

```csharp
// čítanie (default, lacné):
var lang = await db.Languages.FirstOrDefaultAsync(x => x.Code == "sk", ct);

// úprava existujúcej entity — vyžiadaj tracking:
var setting = await db.Settings.AsTracking().FirstAsync(x => x.Key == key, ct);
setting.Value = newValue;
await db.SaveChangesAsync(ct);

// Add / Update / Remove sledujú konkrétnu entitu bez ohľadu na default.
```

## Dôsledky

### Pozitívne
- Vyššia priepustnosť a menej GC tlaku pri cieľovej záťaži.
- **Žiadne zvýšenie HW/SW nárokov** — naopak zlepšuje headroom (viď [požiadavky](../../deployment/requirements.md)).

### Negatívne / pozn.
- Poolovaný DbContext **nesmie držať per-request stav** (mutable polia) — náš nedrží.
- Vývojár si musí pamätať `.AsTracking()` pri load-modify-save (zachytené v konvencii vyššie a
  v [MS SQL](../../data/ms-sql.md)).

## Alternatívy
- **`AddDbContext` (bez poolu)** — jednoduchšie, ale viac alokácií per request; zamietnuté pri tejto škále.
- **Tracking ako default** — zbytočná pamäť/čas pri prevažujúcich čítaniach; zamietnuté.
- **`NoTrackingWithIdentityResolution`** — rieši duplicitné inštancie v grafe za cenu pamäte;
  zavedieme cielene (`.AsNoTrackingWithIdentityResolution()`) až keď to konkrétny dotaz bude potrebovať.

## Súvisiace mikro-optimalizácie (rovnaký commit)
- Rate limiter partituje priamo na `IPAddress` (bez alokácie stringu na každom requeste).
- `reloadOnChange` len v Development (v produkcii bez FileSystemWatcher vlákien).
- `SensitiveValueMasker` porovnáva `OrdinalIgnoreCase` (bez `ToLowerInvariant()` alokácie).
