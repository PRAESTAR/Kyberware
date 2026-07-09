# NuGet balíčky — referenčný zoznam

Verzie sú spravované **centrálne** v [`Directory.Packages.props`](https://github.com/PRAESTAR/Kyberware/blob/develop/Directory.Packages.props). Csproj-y odkazujú balíčky bez `Version` atribútu.

## Microsoft / ASP.NET Core

| Balíček | Verzia | Použitie |
| --- | --- | --- |
| `Microsoft.AspNetCore.OpenApi` | 10.0.7 | OpenAPI dokument v API a hostiteľoch |
| `Microsoft.AspNetCore.Mvc.Testing` | 10.0.7 | `WebApplicationFactory<Program>` v integration testoch |
| `Microsoft.Extensions.Configuration.Abstractions` | 10.0.7 | DI |
| `Microsoft.Extensions.DependencyInjection.Abstractions` | 10.0.7 | DI |
| `Microsoft.Extensions.Hosting.Abstractions` | 10.0.7 | hostiteľské abstrakcie |
| `Microsoft.Extensions.Logging.Abstractions` | 10.0.7 | logovanie |
| `Microsoft.Extensions.Options` | 10.0.7 | options pattern |
| `Microsoft.Extensions.Http` | 10.0.7 | `IHttpClientFactory` |
| `Microsoft.Extensions.Http.Polly` | 10.0.7 | Polly handler integrácia |

## Microsoft Entra (SSO)

| Balíček | Verzia | Použitie |
| --- | --- | --- |
| `Microsoft.Identity.Web` | 4.11.0 | `Kyberware.Api` — resource server, JWT Bearer (`AddMicrosoftIdentityWebApi`) |
| `Microsoft.Identity.Client` | 4.86.0 | `Kyberware.Desktop` — MSAL.NET, public client + PKCE (ADR-0019 bod 2) |

## Natívny klient (MAUI Blazor Hybrid)

| Balíček | Verzia | Použitie |
| --- | --- | --- |
| `Microsoft.Maui.Controls` | dané workloadom (`$(MauiVersion)`) | MAUI runtime |
| `Microsoft.AspNetCore.Components.WebView.Maui` | dané workloadom (`$(MauiVersion)`) | Blazor v natívnom WebView |
| `Microsoft.Extensions.Logging.Debug` | 10.0.9 | debug logging v `Kyberware.Desktop` |
| `LiteDB` | 5.0.21 | offline read-only cache, pure-managed (ADR-0019 bod 5) |
| `System.Security.Cryptography.ProtectedData` | 10.0.9 | Windows DPAPI — ochrana šifrovacieho kľúča cache |

`Microsoft.Maui.Controls`/`Microsoft.AspNetCore.Components.WebView.Maui` používajú `VersionOverride`
namiesto centrálnej správy verzií — MAUI SDK verziu injektuje nainštalovaný workload, nie
`Directory.Packages.props`. Detail: [Deployment → Natívny klient (desktop)](../deployment/desktop-client.md).

## Entity Framework Core (MS SQL)

| Balíček | Verzia | Použitie |
| --- | --- | --- |
| `Microsoft.EntityFrameworkCore` | 10.0.0 | core |
| `Microsoft.EntityFrameworkCore.Design` | 10.0.0 | migrations design-time |
| `Microsoft.EntityFrameworkCore.Relational` | 10.0.0 | shared relational |
| `Microsoft.EntityFrameworkCore.SqlServer` | 10.0.0 | MS SQL provider |
| `Microsoft.EntityFrameworkCore.Tools` | 10.0.0 | `dotnet ef` |

## MongoDB

| Balíček | Verzia | Použitie |
| --- | --- | --- |
| `MongoDB.Driver` | 3.9.0 | MongoDB klient |

## Kryptografia (post-quantum ready)

| Balíček | Verzia | Použitie |
| --- | --- | --- |
| `BouncyCastle.Cryptography` | 2.6.2 | pure-managed PQC (ML-KEM-768, ML-DSA-65) v `Kyberware.Security` — beží aj na Windows Serveri 2019 |

Viď [ADR-0009](../architecture/decisions/0009-post-quantum-readiness.md) a [Vývoj → Kryptografia](../development/cryptography.md).

## Logovanie

| Balíček | Verzia | Použitie |
| --- | --- | --- |
| `Serilog` | 4.2.0 | jadro |
| `Serilog.AspNetCore` | 9.0.0 | integrácia s ASP.NET Core |
| `Serilog.Settings.Configuration` | 9.0.0 | čítanie konfigurácie z `appsettings.json` |
| `Serilog.Sinks.Console` | 6.0.0 | konzolový sink |
| `Serilog.Sinks.File` | 6.0.0 | súborový sink |
| `Serilog.Sinks.EventLog` | 4.0.0 | Windows Event Log |

## Validácia / mapping

| Balíček | Verzia | Použitie |
| --- | --- | --- |
| `FluentValidation` | 11.11.0 | validácia |
| `FluentValidation.AspNetCore` | 11.3.0 | ASP.NET Core integrácia |
| `FluentValidation.DependencyInjectionExtensions` | 11.11.0 | `AddValidatorsFromAssembly...` |
| `Mapster` | 7.4.0 | object mapping |

## Resilience

| Balíček | Verzia | Použitie |
| --- | --- | --- |
| `Polly` | 8.5.0 | retry, circuit breaker, timeout |

## Testovanie

| Balíček | Verzia | Použitie |
| --- | --- | --- |
| `xunit` | 2.9.3 | test framework |
| `xunit.runner.visualstudio` | 3.1.4 | runner pre VS / `dotnet test` |
| `Microsoft.NET.Test.Sdk` | 17.14.1 | testové SDK |
| `FluentAssertions` | 7.0.0 | assertions |
| `NSubstitute` | 5.3.0 | mocky |
| `Testcontainers.MsSql` | 4.1.0 | ephemeral MS SQL |
| `Testcontainers.MongoDb` | 4.1.0 | ephemeral MongoDB |
| `coverlet.collector` | 6.0.4 | code coverage |

## Tranzitívne piny (CVE fixes)

| Balíček | Verzia | Dôvod |
| --- | --- | --- |
| `System.Security.Cryptography.Xml` | 10.0.7 | Riešenie [GHSA-37gx-xxp4-5rgx](https://github.com/advisories/GHSA-37gx-xxp4-5rgx) a [GHSA-w3x6-4m5h-cxqf](https://github.com/advisories/GHSA-w3x6-4m5h-cxqf) — vulnerabilný v ranejších 9.0.x |

## Aktualizačná politika

- **Patch** verzie (10.0.x → 10.0.y) — povolené automaticky cez Renovate / Dependabot.
- **Minor** verzie — schválené po review.
- **Major** verzie — vlastný feat/chore PR + ADR ak je to architektonická zmena.

## Kontrola zraniteľností

```powershell
dotnet list Kyberware.slnx package --vulnerable --include-transitive
```

CI pipeline môže túto kontrolu spúšťať pri každom builde.
