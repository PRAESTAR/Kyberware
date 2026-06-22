# Kyberware.Web — hostiteľ Blazor WASM

`Kyberware.Web` je ASP.NET Core hostiteľ, ktorý:

1. **Servuje** Blazor WebAssembly bundle z `Kyberware.Web.Client`.
2. **Vystavuje admin endpointy** pre potreby SPA klienta (config view, health, neskôr auth, audit).
3. **Nikdy** nevystavuje verejné integračné API — to je vec `Kyberware.Api`.

## Prepojenie s Web.Client

Kyberware.Web má project reference na Web.Client. Pri builde / publishe sa automaticky vyrobí WASM bundle a pribalí do `wwwroot/_framework/`.

```xml title="Kyberware.Web.csproj (vybrané)"
<ItemGroup>
  <ProjectReference Include="..\Kyberware.Web.Client\Kyberware.Web.Client.csproj" />
</ItemGroup>

<ItemGroup>
  <PackageReference Include="Microsoft.AspNetCore.Components.WebAssembly.Server" />
  ...
</ItemGroup>
```

V `Program.cs` aktivujeme servovanie WASM a fallback:

```csharp title="Program.cs (kľúčové riadky)"
app.UseBlazorFrameworkFiles();
app.UseStaticFiles();

app.UseRouting();

var adminGroup = app.MapGroup("/api/admin");
adminGroup.MapAdminConfigurationEndpoints();
adminGroup.MapAdminHealthEndpoints();

app.MapFallbackToFile("index.html");
```

Tým ASP.NET Core:

- Vie servovať `_framework/blazor.boot.json`, `_framework/dotnet.wasm`, atď.
- Statické súbory (`/css/app.css`, scoped CSS) idú cez `UseStaticFiles`.
- API endpointy sa rozpoznajú prv ako fallback.
- Akýkoľvek zvyšok (napr. `/configuration`) ide do `index.html` — Blazor router potom prevezme.

## Admin endpointy

Definované v `src/Kyberware.Web/Endpoints/`:

### `GET /api/admin/health`

```csharp title="AdminHealthEndpoints.cs"
app.MapGet("/health", (IHostEnvironment env) => Results.Ok(new
{
    status = "ok",
    service = "Kyberware.Web",
    environment = env.EnvironmentName,
    version = typeof(AdminHealthEndpoints).Assembly.GetName().Version?.ToString() ?? "0.0.0",
    utcNow = DateTimeOffset.UtcNow,
}));
```

### `GET /api/admin/configuration`

Vráti **efektívnu konfiguráciu** s maskovaním citlivých hodnôt — pozri [Referencia → Konfigurácia](../reference/configuration.md). Citlivé kľúče (heslá, tokeny, connection stringy) maskuje regulárny výraz a heuristika.

DTO: `Kyberware.Shared.Configuration.ConfigurationViewDto`.

## Logovanie

Identicky ako Api — Serilog s konzolu, súbory v `logs/` a Windows Event Log.

```json title="appsettings.json (Serilog)"
"Serilog": {
  "Using": [ "Serilog.Sinks.Console", "Serilog.Sinks.File", "Serilog.Sinks.EventLog" ],
  "MinimumLevel": {
    "Default": "Information",
    "Override": {
      "Microsoft.AspNetCore": "Warning",
      "Microsoft.EntityFrameworkCore": "Warning"
    }
  },
  "WriteTo": [
    { "Name": "Console" },
    {
      "Name": "File",
      "Args": {
        "path": "logs/kyberware-web-.log",
        "rollingInterval": "Day",
        "retainedFileCountLimit": 14
      }
    }
  ]
}
```

## Bezpečnosť admin endpointov

V tomto bode **nemajú autorizáciu**. Pred nasadením do produkcie:

1. Pridať autentifikáciu (Windows auth / cookie / OIDC).
2. Označiť endpoint group atribútom `.RequireAuthorization("AdminPolicy")`.
3. Preverené ADR pre auth model.

Aktuálne sú endpointy zámerne otvorené, lebo platforma ešte nemá usermanagement. **Pred nasadením** — povinný gate v deployment runbooku.
