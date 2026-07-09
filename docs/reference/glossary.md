# Slovník pojmov

## A

**ADR** — *Architecture Decision Record*. Dokument zachytávajúci architektonické rozhodnutie, jeho kontext, dôsledky a alternatívy. V projekte v `docs/architecture/decisions/`.

**Agregátny koreň** — entita, ktorá je vstupný bod do agregátu. Repozitár pracuje iba s agregátnymi koreňmi (`IAggregateRoot` v Kyberware.Domain).

**AOT** — *Ahead-of-Time* kompilácia. V kontexte MAUI zrýchľuje štart natívneho klienta za cenu dlhšieho buildu.

**ASP.NET Core** — webový framework Microsoftu pre .NET. Hostiteľ pre `Kyberware.Api`.

## B

**Blazor** — komponentový UI framework s C#. Pôvodne bežal ako browser WebAssembly SPA (`Kyberware.Web.Client`, zrušené ADR-0019); od ADR-0019 sa použije v natívnom desktop klientovi cez **MAUI Blazor Hybrid**.

## C

**Central Package Management** — feature .NET SDK pre centrálne pinning verzií NuGet balíčkov v `Directory.Packages.props`.

**Clean Architecture** — vrstvený architektonický štýl s pravidlom *dependency points inwards*. V projekte 4 vrstvy: Domain, Application, Infrastructure, Shared.

**Command** — operácia, ktorá mení stav (CQRS termín). V projekte `Create<X>Command`.

**Conventional Commits** — štandard formátovania commit správ (`feat:`, `fix:`, ...). Používame v projekte.

**CQRS** — *Command Query Responsibility Segregation*. Oddelenie write (Command) a read (Query) ciest. Projekt je *CQRS-friendly* — pripravené, ale nie striktné.

## D

**DI** — *Dependency Injection*. Mechanizmus poskytovania závislostí cez konštruktor. ASP.NET Core má vstavaný kontajner.

**Domain entity** — objekt s identitou a životným cyklom. Bázová `Entity` v `Kyberware.Domain.Common`.

**DTO** — *Data Transfer Object*. Objekt prepravujúci dáta medzi vrstvami / sieťou. V `Kyberware.Shared` ak ide medzi natívnym klientom a serverom.

## E

**EF Core** — *Entity Framework Core*. ORM pre relačné databázy. V projekte verzia 10 nad MS SQL.

**Endpoint** — koncový bod HTTP API (controller action alebo minimal-API mapovanie).

## H

**HTTP klient** — `HttpClient` registrovaný cez `IHttpClientFactory`. Pre integrácie s Polly resilience.

## I

**IIS** — *Internet Information Services*. Webový server Microsoftu, hosting na Windows Server 2019.

**`IHostEnvironment`** — DI služba poskytujúca informácie o prostredí (`EnvironmentName`, `ApplicationName`).

**Integrácia** — prepojenie Kyberware s externým systémom (SAP, CRM, webhook, ...).

## L

**LibMan** — *Library Manager*. Nástroj Microsoftu pre správu front-end závislostí (CDN providers ako jsdelivr, unpkg).

**LTS** — *Long-Term Support*. Verzia .NET s dlhodobou podporou (typicky ~3 roky). .NET 10 je LTS.

## M

**Migration** — EF Core migrácia. C# trieda popisujúca zmenu schémy DB. Aplikuje sa cez `dotnet ef database update`.

**Minimal API** — ASP.NET Core spôsob definovania endpointov bez controllerov, cez `app.MapGet(...)`. V projekte pre admin endpointy v `Kyberware.Api` (`/api/v1/admin/*`).

**MongoDB** — dokumentová NoSQL databáza. V projekte pre raw payloady, eventy.

**MS SQL** — Microsoft SQL Server. Relačná DB pre transakčné dáta.

## O

**OpenAPI** — štandard pre opis REST API (predtým Swagger). V .NET 10 natívne cez `Microsoft.AspNetCore.OpenApi`.

**`IOptions<T>`** — DI vzor pre prístup k typovaným konfiguračným sekciám.

**Outbox pattern** — vzor pre konzistentné publikovanie eventov v transakčnom kontexte (uložiť event do tabuľky v rovnakej transakcii ako business zmenu, neskôr publikovať).

## P

**Polly** — knižnica pre resilience (retry, circuit breaker, timeout, bulkhead).

**Publish** — `dotnet publish` výsledok pripravený na deployment.

## R

**Razor komponent** — `*.razor` súbor v Blazor. Kombinácia HTML šablóny a C# kódu. V natívnom desktop klientovi (MAUI Blazor Hybrid) sa renderuje v natívnom WebView, nie ako WASM v prehliadači.

**Repository** — vzor pre abstrakciu prístupu k dátam. V projekte `IRepository<T>` v Domain, implementácie v Infrastructure.

**Result pattern** — návratový typ kombinujúci úspech alebo chybu bez výnimiek. V projekte `Result` / `Result<T>` v `Kyberware.Shared.Results`.

## S

**Serilog** — logovacia knižnica. V projekte sinky: Console, File, EventLog.

**SPA** — *Single Page Application*. Aplikácia, ktorá načíta jeden HTML dokument a ďalej interaktívne mení obsah cez JS / WASM.

**SSR** — *Server-Side Rendering*. Generovanie HTML na serveri pred odoslaním klientovi. V projekte **nepoužívame** — `Kyberware.Api` je čisté REST API bez servrovaného UI (ADR-0019).

## T

**Testcontainers** — knižnica pre spúšťanie ephemeral Docker kontajnerov v testoch (MS SQL, MongoDB).

**Trusted_Connection** — Windows authentication k MS SQL cez identitu procesu (alebo MSA).

## U

**Use case** — aplikačná operácia v Application vrstve. Implementuje sa ako Command alebo Query handler.

## V

**Value Object** — objekt s rovnosťou cez hodnotu (nie cez ID). Implementujeme cez C# `record`.

## W

**WASM** — *WebAssembly*. Bytecode pre prehliadače; v Blazor WASM beží .NET runtime + assembly. Historicky použité v `Kyberware.Web.Client` (zrušené ADR-0019) — natívny klient (MAUI Blazor Hybrid) beží ako natívny proces, nie ako WASM v prehliadači.

**Webhook** — HTTP POST endpoint, na ktorý partner posiela udalosť. Implementujeme v `Kyberware.Api/Controllers/Webhooks/`.

**Windows Server 2019** — cieľové OS pre nasadenie. Vyžaduje ASP.NET Core 10 Hosting Bundle.
