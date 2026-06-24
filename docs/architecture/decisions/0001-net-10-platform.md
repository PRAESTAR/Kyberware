# ADR-0001: .NET 10 ako runtime platforma

* **Status:** prijaté
* **Dátum:** 2026-04-29

## Kontext

Pre platformu Kyberware potrebujeme runtime, ktorý:

- má **dlhodobú podporu** od Microsoftu (LTS),
- je **kompatibilný s Windows Server 2019** (požiadavka na hosting),
- má vyspelý ekosystém pre **integračné API** a **SPA frontend**,
- má **moderný jazyk** (C# 13+) a moderné knižnice (EF Core, ASP.NET Core, Blazor).

## Rozhodnutie

Použijeme **.NET 10 (LTS)** ako jednotnú runtime platformu pre celý solution. SDK verzia je pinnutá v `global.json` na `10.0.203` s `rollForward: latestFeature`.

## Dôsledky

### Pozitívne

- LTS podpora podľa [politiky Microsoftu](https://dotnet.microsoft.com/platform/support/policy/dotnet-core).
- Natívny **Microsoft.AspNetCore.OpenApi** namiesto Swashbuckle — menej tranzitívnych závislostí.
- **C# 13** features (collection expressions, primary constructors v rozsahu, file-scoped namespaces).
- **Blazor WebAssembly** v stabilnej forme s AOT kompilovaním a interactive render modes.
- Centrálna správa balíčkov (`Directory.Packages.props`) je v .NET 10 plne podporovaná.

### Negatívne

- Vyžaduje **ASP.NET Core 10.0 Hosting Bundle** na cieľovom Windows Serveri.
- Niektoré tretie strany majú oneskorené aktualizácie na .NET 10 (napr. niektoré drivery).

### Riziká

- **Servicing updates** prinášajú nové verzie tranzitívnych balíčkov — central package management ich musí občasne synchronizovať (napr. všetko `Microsoft.Extensions.*` na `10.0.x`).

## Alternatívy

- **.NET 9 (STS)** — kratšia podpora (~18 mesiacov), nutnosť skoršej migrácie.
- **.NET Framework 4.8** — zastaraný, žiadny moderný Blazor, žiadny cross-platform.
- **.NET 8 (LTS)** — staršia LTS, ale chýbajú nové features Blazor 10 a OpenAPI 10.

Voľbou .NET 10 získavame najdlhšiu podporu a najmodernejšie features bez kompromisu pre Windows Server hosting.
