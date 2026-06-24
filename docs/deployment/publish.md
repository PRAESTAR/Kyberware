# Publish — build a balenie artefaktov

Tento dokument popisuje, ako vyrobiť production-ready publish artefakty.

## Lokálny publish

```powershell
# z koreňa repozitára
$root = (Get-Location).Path

# Web (pribalí WASM bundle z Web.Client cez project reference)
dotnet publish "$root/src/Kyberware.Web/Kyberware.Web.csproj" `
    -c Release `
    -o "$root/publish/web" `
    /p:UseAppHost=false

# Api
dotnet publish "$root/src/Kyberware.Api/Kyberware.Api.csproj" `
    -c Release `
    -o "$root/publish/api" `
    /p:UseAppHost=false
```

`UseAppHost=false` — pre IIS hosting nepotrebujeme native exe wrapper.

## Štruktúra `publish/web/`

```text
publish/web/
├── Kyberware.Web.dll
├── Kyberware.Web.deps.json
├── Kyberware.Web.runtimeconfig.json
├── Kyberware.Application.dll
├── Kyberware.Domain.dll
├── Kyberware.Infrastructure.dll
├── Kyberware.Shared.dll
├── kyberware.json          # centrálny config (zdieľaný oboma hostiteľmi)
├── kyberware.Development.json
├── build-info.json         # verzia + commit + čas buildu (generované)
├── web.config             # automaticky generované pre IIS
└── wwwroot/
    ├── _framework/        # WASM bundle
    │   ├── dotnet.js
    │   ├── dotnet.wasm
    │   └── ...
    ├── css/
    └── index.html
```

## CI publish (GitHub Actions plánované)

```yaml title=".github/workflows/build.yml (návrh)"
name: build
on:
  push:
    branches: [devel, main]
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
      - run: dotnet publish src/Kyberware.Web/Kyberware.Web.csproj -c Release -o publish/web
      - run: dotnet publish src/Kyberware.Api/Kyberware.Api.csproj -c Release -o publish/api
      - uses: actions/upload-artifact@v4
        with:
          name: kyberware-${{ github.sha }}
          path: publish/
```

## AOT pre WASM (voliteľné)

Pre menší bundle a rýchlejší runtime — pridaj do `Kyberware.Web.Client.csproj`:

```xml
<PropertyGroup>
    <RunAOTCompilation>true</RunAOTCompilation>
</PropertyGroup>
```

**Pozor:** AOT publish je výrazne pomalší (10–20 min) a vyžaduje **wasm-tools workload**:

```powershell
dotnet workload install wasm-tools
```

## Verzionovanie

Verzia `0.1.0` je v `Directory.Build.props`:

```xml
<Version>0.1.0</Version>
```

CI môže overridnúť cez `/p:Version=$(GitVersion_SemVer)` alebo ručne pred releasom.

## Testovacie nasadenie pred produkciou

1. **Staging** server s identickou konfiguráciou ako produkcia.
2. **Smoke test** SPA + admin endpointy + API health.
3. **Load test** (neskôr — k6, JMeter alebo Bombardier).

## Dekomisácia starých verzií

Pri publishi do `C:\inetpub\kyberware\web\` **prepisujeme** existujúce súbory. Pre rollback držíme **archív predchádzajúceho publishu** v `C:\inetpub\kyberware\.archive\<timestamp>\`.

```powershell
# pred deploy
$archive = "C:\inetpub\kyberware\.archive\$(Get-Date -Format yyyyMMdd-HHmmss)"
New-Item -ItemType Directory -Path $archive
Copy-Item "C:\inetpub\kyberware\web\*" -Destination $archive -Recurse

# v prípade rollback
Copy-Item "$archive\*" -Destination "C:\inetpub\kyberware\web\" -Recurse -Force
Restart-WebAppPool -Name "Kyberware.Web"
```
