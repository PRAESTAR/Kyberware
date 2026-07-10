# Publish — build a balenie artefaktov

Tento dokument popisuje, ako vyrobiť production-ready publish artefakty. Od
[ADR-0019](../architecture/decisions/0019-desktop-client-architecture.md) sa publikuje jediný
hostiteľ, `Kyberware.Api`.

## Lokálny publish

```powershell
# z koreňa repozitára
$root = (Get-Location).Path

dotnet publish "$root/src/Kyberware.Api/Kyberware.Api.csproj" `
    -c Release `
    -o "$root/publish/api" `
    /p:UseAppHost=false
```

`UseAppHost=false` — pre IIS hosting nepotrebujeme native exe wrapper.

## Štruktúra `publish/api/`

```text
publish/api/
├── Kyberware.Api.dll
├── Kyberware.Api.deps.json
├── Kyberware.Api.runtimeconfig.json
├── Kyberware.Application.dll
├── Kyberware.Domain.dll
├── Kyberware.Infrastructure.dll
├── Kyberware.Security.dll
├── Kyberware.Shared.dll
├── kyberware.json          # centrálny config
├── kyberware.Development.json
├── build-info.json         # verzia + commit + čas buildu (generované)
└── web.config              # automaticky generované pre IIS
```

## CI — build a testy (GitHub Actions)

Kompletný prehľad všetkých pipeline a delivery tokov je v [CI/CD — automatizácia delivery](ci-cd.md).
CI brána beží v [`.github/workflows/build.yml`](https://github.com/PRAESTAR/Kyberware/blob/develop/.github/workflows/build.yml):
na push/PR do `master`/`develop` (mimo čisto-docs zmien) spustí na **windows-2022** runneri
`maui-windows` workload, `dotnet restore` → `build -c Release` → `test` nad celým
`Kyberware.slnx`. `TreatWarningsAsErrors`, NuGet audit a security analyzéry blokujú build.
Dokumentáciu zvlášť kontroluje `docs.yml` (`mkdocs build --strict`).

**Publish artefakty API CI zatiaľ nevyrába** — `dotnet publish` (vyššie) je manuálny krok;
automatizuje sa spolu s deploy pipeline, keď bude rozhodnutý cieľ distribúcie.
**Desktop klient už automatizovaný je**: tag `klient-X.Y.Z` → `klient-release.yml`
(Velopack balíček + GitHub Release) → update feed na IIS — celý proces v
[Delivery klienta](client-delivery.md).

## Verzionovanie

Verzia je v `Directory.Build.props` (jediný zdroj pravdy, zrkadlený v `version.json`):

```xml
<Version>1.0.0</Version>
```

CI môže overridnúť cez `/p:Version=$(GitVersion_SemVer)` alebo ručne pred releasom.

## Testovacie nasadenie pred produkciou

1. **Staging** server s identickou konfiguráciou ako produkcia.
2. **Smoke test** — API health + prihlásenie natívneho klienta (PKCE) + admin endpoint.
3. **Load test** (neskôr — k6, JMeter alebo Bombardier).

## Dekomisácia starých verzií

Pri publishi do `C:\inetpub\kyberware\api\` **prepisujeme** existujúce súbory. Pre rollback držíme **archív predchádzajúceho publishu** v `C:\inetpub\kyberware\.archive\<timestamp>\`.

```powershell
# pred deploy
$archive = "C:\inetpub\kyberware\.archive\$(Get-Date -Format yyyyMMdd-HHmmss)"
New-Item -ItemType Directory -Path $archive
Copy-Item "C:\inetpub\kyberware\api\*" -Destination $archive -Recurse

# v prípade rollback
Copy-Item "$archive\*" -Destination "C:\inetpub\kyberware\api\" -Recurse -Force
Restart-WebAppPool -Name "Kyberware.Api"
```
