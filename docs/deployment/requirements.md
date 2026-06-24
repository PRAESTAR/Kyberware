# Minimálne požiadavky — HW a SW

> Cieľ je **standalone Windows Server + IIS** (ADR-0005); MS SQL a MongoDB typicky bežia na
> **tom istom serveri**. Ak sú DB na samostatnom stroji, aplikačný server potrebuje menej RAM a disku.
>
> Dimenzované na produkčnú záťaž: **~1 000 súčasných (real-time) používateľov**,
> **500 000 týždenne aktívnych (WAU)**, **1,5 mil. registrovaných** v databáze.

## Produkčný server — hardvér

| Zdroj | Minimum | Odporúčané (cieľová záťaž) |
| --- | --- | --- |
| CPU | **8 jadier** x64 | **16 jadier** x64 |
| RAM | **32 GB** | **64 GB** |
| Disk | **250 GB NVMe SSD** | **500 GB+ NVMe**; oddelené volume: OS / SQL data / SQL log / Mongo / logy+zálohy |
| Sieť | 1 Gbps NIC | 1 Gbps+ (ideálne redundantná) |

**Dimenzovanie:** ~1 000 súčasných používateľov je pre ASP.NET Core (async) ľahká záťaž — úzkym
hrdlom je dátová vrstva. 1,5M registrovaných + 500K WAU určuje hlavne **RAM na cache** (SQL buffer
pool + Mongo WiredTiger) a **disk IOPS**.

!!! note "Ladenie co-located databáz"
    - **MS SQL Server Standard** (nie Express — strop 10 GB DB / 1 GB buffer pool nepostačí).
    - Nastav **SQL `max server memory`** a **Mongo WiredTiger cache**, nech sa DB navzájom ani
      s aplikáciou nevyhladujú (pri 64 GB napr. ~24 GB SQL / ~16 GB Mongo / zvyšok app + OS).
    - **SQL transakčný log na samostatný disk** (sekvenčné zápisy); DB data na NVMe (IOPS).
    - Zálohy potrebujú miesto — samostatný volume alebo mimo stroja.
    - Efektivitu na jednom serveri držia praktiky z [ADR-0008](../architecture/decisions/0008-security-and-scalability-baseline.md)
      (indexy, stránkovanie, connection pooling, async all-the-way).

## Produkčný server — softvér

| Komponent | Minimum |
| --- | --- |
| OS | **Windows Server 2019** x64 (Standard), plne aktualizovaný (funguje aj 2022) |
| Web server | **IIS 10.0** + ASP.NET Core Module (ANCM, in-process) |
| .NET | **ASP.NET Core 10.0 Hosting Bundle** (runtime + ANCM), x64 |
| Relačná DB | **MS SQL Server 2019** alebo 2022, edícia **Standard** |
| Dokumentová DB | **MongoDB 6.0** alebo 7.0 |
| TLS | platný certifikát, **TLS 1.2+** |
| Shell | Windows PowerShell **5.1** (in-box) alebo PowerShell 7 |

!!! info "Post-quantum TLS"
    Windows Server 2019 nemá PQC TLS (Schannel). Aplikácia je **PQC-ready** na app-level cez
    `Kyberware.Security` ([ADR-0009](../architecture/decisions/0009-post-quantum-readiness.md));
    hybridné PQC TLS príde s novším OS alebo PQC-schopným reverse proxy.

## Vývojové prostredie

| Komponent | Minimum |
| --- | --- |
| OS | Windows 10/11 alebo Windows Server, x64 |
| .NET SDK | **10.0.203+** (viď `global.json`, `rollForward: latestFeature`) |
| Nástroje | Git, IDE (VS 2022 / VS Code / Rider) |
| DB (voliteľné) | lokálny MS SQL (Express/LocalDB/Developer), lokálny MongoDB |
| Docker (voliteľné) | Docker Desktop — pre budúce Testcontainers integračné testy |
| Dokumentácia (voliteľné) | Python 3 + pip (MkDocs Material) |

## Klient (Blazor WASM SPA)

- Moderný **evergreen** prehliadač s podporou **WebAssembly**: Chrome/Edge 90+, Firefox (aktuálny), Safari 15+.
