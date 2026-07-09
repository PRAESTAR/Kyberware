# Deployment — prehľad

Kyberware sa nasadzuje na **Windows Server 2019 + IIS** (rozhodnutie [ADR-0005](../architecture/decisions/0005-iis-windows-server-2019.md)).
Od [ADR-0019](../architecture/decisions/0019-desktop-client-architecture.md) je nasadenie **jedna
IIS aplikácia** (`Kyberware.Api`) — natívny desktop klient, mobil aj externí partneri sa naň
pripájajú rovnako.

## Architektúra nasadenia

```mermaid
flowchart LR
    Internet([Internet / interná sieť])
    subgraph WinSrv[Windows Server 2019]
        subgraph IIS
            ApiSite[Site: kyberware-api<br/>Kyberware.Api]
        end
        SQL[(MS SQL Server)]
        Mongo[(MongoDB)]
    end

    Internet -->|HTTPS| ApiSite
    ApiSite -->|EF Core| SQL
    ApiSite -->|MongoDB.Driver| Mongo
```

## Komponenty na cieľovom serveri

| Komponent | Verzia / detail |
| --- | --- |
| Windows Server | 2019 (extended support) |
| IIS | 10.0 |
| .NET Hosting Bundle | ASP.NET Core 10.0 |
| MS SQL Server | 2019 alebo 2022 |
| MongoDB | 6.0 alebo 7.0 |
| HTTPS certifikát | enterprise CA alebo win-acme |

## Predpoklady pred prvým deploymentom

- [ ] Nainštalovaný **ASP.NET Core 10.0 Hosting Bundle** (z [oficiálnej stránky](https://dotnet.microsoft.com/download/dotnet/10.0)).
- [ ] **MS SQL** dostupný a Windows account app pool-u má `db_datareader`/`db_datawriter` na `Kyberware` databáze (alebo `db_owner` v dev/staging).
- [ ] **MongoDB** dostupný — connection string aktuálny v `config/kyberware.json` (alebo override).
- [ ] **HTTPS certifikát** importovaný v IIS.
- [ ] **Logy** majú write prístup do `logs/` pod-priečinka aplikácie.
- [ ] **Event Log source** vytvorený (pre Serilog Sinks.EventLog) — bežne sa vytvorí pri prvom Run-ase ako Administrator, alebo manuálne cez `eventcreate /SO Kyberware.Api /T INFORMATION /ID 1 /L APPLICATION /D init`.

## Životný cyklus deploymentu

1. **Build** — CI vyrobí publish artefakty pre `Kyberware.Api`.
2. **Smoke testy** v staging — health endpointy musia odpovedať.
3. **Backup** — DBA spraví zálohu MS SQL.
4. **EF migrácie** — `dotnet ef database update` voči produkčnej DB.
5. **Stop IIS site** alebo recyklácia app pool-u.
6. **Xcopy** publish artefaktov do cieľového priečinka.
7. **Start IIS site** — overiť `/api/v1/health` a (za loginom/Development) `/api/v1/admin/info`.
8. **Smoke** natívneho klienta — prihlásenie (PKCE) a volanie admin API.

Detailný runbook: [IIS](iis.md). Skripty: [Publish](publish.md).
