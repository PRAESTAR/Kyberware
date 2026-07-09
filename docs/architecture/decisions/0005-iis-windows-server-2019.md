# ADR-0005: IIS na Windows Server 2019 ako hostiteľ

* **Status:** čiastočne supersedované [ADR-0019](0019-desktop-client-architecture.md)
* **Dátum:** 2026-04-29

!!! info "Čiastočne supersedované"
    Voľba IIS na Windows Server 2019 ako hostiteľa **ostáva platná**. Topológia „dva site-y"
    (`Kyberware.Web` + `Kyberware.Api`) popísaná nižšie je zrušená —
    [ADR-0019](0019-desktop-client-architecture.md) zavádza **jedinú IIS aplikáciu**
    (`Kyberware.Api`), na ktorú sa pripája natívny klient, mobil aj partneri. Aktuálny runbook:
    [Deployment → IIS](../../deployment/iis.md).

## Kontext

Cieľové prostredie je dané zákazníkom — **Windows Server 2019** s nainštalovaným **IIS** a integráciou s **MS SQL Server** (typicky Active Directory + Trusted_Connection). Linux / Kubernetes nie je v tomto deploymente dostupný.

## Rozhodnutie

Aplikáciu nasadíme cez **IIS** ako dva samostatné site-y (alebo aplikácie pod jedným site-om):

- `Kyberware.Web` — slúži Blazor WASM bundle a admin endpointy.
- `Kyberware.Api` — verejné integračné API.

Použijeme **in-process hosting model** (default v ASP.NET Core 10) cez **ASP.NET Core 10.0 Hosting Bundle**.

Logy idú cez **Serilog** do:

- konzoly,
- súborov v `logs/` (rolling daily, 14 dní retencie),
- **Windows Event Logu** (operatívny dohľad cez Event Viewer).

## Dôsledky

### Pozitívne

- **Štandardný enterprise hosting** — DBA / IT-operations vie spravovať IIS.
- **Trusted_Connection** k MS SQL cez identitu app pool-u (žiadne heslá v configu).
- **Event Log integrácia** — chyby sa objavia v existujúcich monitoring systémoch.
- IIS rieši **HTTPS, HTTP/2, kompresiu, statické súbory** out of the box. WASM bundle sa servuje rýchlo.
- **No Managed Code app pool** — IIS nevynucuje .NET Framework runtime, ASP.NET Core má vlastný.

### Negatívne

- **Manuálne nasadenie** (publish + xcopy). Neskôr môžeme automatizovať cez Web Deploy alebo Octopus.
- IIS reštart pri každej aktualizácii — krátky výpadok. Mitigácia cez **load balancer** (ak je k dispozícii) alebo blue/green deployment.
- Bez Linux/Kubernetes sa **strácajú benefity kontajnerizácie** — žiadne side-car, žiadne service mesh.

### Riziká

- **Stará verzia OS** (Windows Server 2019) — prešla do extended support od 2024-01-09. Treba mať plán prechodu na 2022/2025.
- **Active Directory / Kerberos** problémy môžu komplikovať MS SQL Trusted_Connection — riešime cez Managed Service Accounts.

## Konfiguračné poznámky

- IIS app pool: **No Managed Code**.
- App pool identity: **Network Service** alebo **Managed Service Account**.
- Web a Api môžu zdieľať jeden site na rôznych virtuálnych adresároch (`/admin`, `/api`) **alebo** byť dva samostatné site-y na rôznych portoch.
- HTTPS certifikát spravuje IIS (napr. cez win-acme alebo enterprise CA).

## Alternatívy

- **Linux + nginx** — nedostupné v zákazníckom prostredí.
- **Kestrel ako Windows service** (bez IIS) — menej štandardné v enterprise, chýba reverzné proxy a hot restart.
- **Azure App Service / Container Apps** — porušuje požiadavku on-premise.

IIS na Windows Server 2019 je daný kontextom; rozhodnutie spočíva v **akceptovaní obmedzení** a optimalizácii deploymentu pre toto prostredie.
