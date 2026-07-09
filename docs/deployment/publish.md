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

## CI publish (GitHub Actions plánované)

```yaml title=".github/workflows/build.yml (návrh)"
name: build
on:
  push:
    branches: [develop, master]
  pull_request:
jobs:
  build:
    runs-on: windows-2022
    steps:
      - uses: actions/checkout@v4
      - uses: actions/setup-dotnet@v4
        with:
          dotnet-version: '10.0.x'
      - run: dotnet restore Kyberware.slnx
      - run: dotnet build Kyberware.slnx -c Release --no-restore
      - run: dotnet test Kyberware.slnx -c Release --no-build
      - run: dotnet publish src/Kyberware.Api/Kyberware.Api.csproj -c Release -o publish/api
      - uses: actions/upload-artifact@v4
        with:
          name: kyberware-${{ github.sha }}
          path: publish/
```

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
