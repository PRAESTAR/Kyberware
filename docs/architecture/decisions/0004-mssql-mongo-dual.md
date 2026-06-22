# ADR-0004: Dvojitá dátová vrstva — MS SQL + MongoDB

* **Status:** prijaté
* **Dátum:** 2026-04-29

## Kontext

Kyberware spracúva dva typy dát:

1. **Štruktúrované, transakčné dáta** — používatelia, integrácie, audit log, konfigurácie integrácií. Vzťahy, integrita, ACID.
2. **Pološtruktúrované / dokumentové dáta** — payloady z externých systémov, integračné správy, raw response cachy. Schéma sa mení podľa partnera.

Jediný typ DB by buď stratil ACID záruky pre kritické dáta, alebo by sa lámal pri nepravidelných JSON dokumentoch.

## Rozhodnutie

Použijeme **MS SQL Server** pre transakčné dáta a **MongoDB** pre dokumentové dáta. Obidve sú prístupné cez Infrastructure vrstvu — `Kyberware.Infrastructure`.

- **MS SQL** cez **Entity Framework Core 10** (`KyberwareDbContext`).
- **MongoDB** cez **MongoDB.Driver 3.x** (`MongoContext` + `MongoOptions`).

Connection stringy sú v centrálnom `config/kyberware.json` v sekciách `Database:SqlServer:ConnectionString` a `Database:Mongo:ConnectionString`.

## Dôsledky

### Pozitívne

- **Správny nástroj na správny problém** — relácie a transakcie v SQL, voľná schéma v Mongo.
- Externé integrácie posielajú JSON, ktorý vieme **uložiť ako dokument** bez schémy.
- EF Core poskytuje migrácie, LINQ a tracking pre relácie. MongoDB.Driver poskytuje strongly-typed kolekcie.

### Negatívne

- **Dva stacky** na nasadenie a monitorovanie (DBA musí spravovať obe).
- **Cross-store transakcie** sú zložité — ak business operácia musí ovplyvniť oboje, riešime to cez **outbox pattern** (Mongo write + SQL outbox + background relay).
- Vývojár musí vedieť **kedy použiť ktorú DB** — pravidlo nižšie.

### Riziká

- Risk **rozdielnych zálohovacích politík** — DBA musí dohodnúť konzistentný recovery plán.
- Bez disciplíny začnú dáta tiecť do nesprávneho úložiska.

## Pravidlo: kedy použiť ktorú DB

| Použi MS SQL ak... | Použi MongoDB ak... |
| --- | --- |
| Dáta majú **stálu schému** | Schéma sa **mení** podľa zdroja |
| Potrebuješ **vzťahy / cudzie kľúče** | Dáta sú **samostatné dokumenty** |
| Operácia musí byť **transakčná** | Stačí eventuálna konzistencia |
| Dáta sú **v rozsahu MB**, nie GB jednorazovo | Veľké JSON payloady, raw eventy |
| Robíš agregácie cez **JOIN** | Robíš **document-level** agregácie |

## Alternatívy

- **Iba MS SQL** — JSON columns vedia uložiť dokumenty, ale výkon a indexovanie sú slabšie ako v Mongo. Querovanie nested polí je pohodlnejšie v Mongo.
- **Iba MongoDB** — straty ACID pre relačné dáta, drahšia konzistentnosť kritických entít.
- **PostgreSQL + JSONB** — silná kombinácia, ale neakceptovateľná pre Windows Server 2019 deployment v zákazníckom prostredí, kde MS SQL je už licenčne pokrytý.
