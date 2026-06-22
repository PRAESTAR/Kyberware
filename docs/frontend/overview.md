# Frontend — prehľad

Frontend platformy je projekt **`Kyberware.Web.Client`** — pure Blazor WebAssembly SPA. Buduje sa do statických súborov, ktoré servuje hostiteľ `Kyberware.Web`.

## Stack

| Vrstva | Technológia |
| --- | --- |
| Runtime | Blazor WebAssembly (.NET 10) |
| CSS | Vlastný systém (`kw-` triedy, bez frameworku) |
| Routing | `Microsoft.AspNetCore.Components.Routing.Router` |
| HTTP | `HttpClient` + `IHttpClientFactory` (pomenované klienty) |
| State | žiaden globálny store zatiaľ — komponentové state-y |
| Build | `dotnet publish` cez `Microsoft.NET.Sdk.BlazorWebAssembly` |

## Adresárová štruktúra

```text
src/Kyberware.Web.Client/
├── App.razor                  # router + DefaultLayout
├── _Imports.razor             # globálne using-y
├── Program.cs                 # WebAssemblyHostBuilder, DI
├── Layout/
│   ├── MainLayout.razor       # navbar + main + footer
│   └── NavMenu.razor          # navbar (burger toggle, vlastné kw- triedy)
├── Pages/
│   ├── Home.razor             # /
│   ├── Configuration.razor    # /configuration
│   └── NotFound.razor         # /not-found (z Router)
├── Services/
│   ├── IConfigurationClient.cs
│   └── ConfigurationClient.cs
└── wwwroot/
    ├── index.html             # bootstrap HTML pre WASM
    └── css/app.css            # celý vlastný štýlový systém (kw-)
```

## Kompilačný a runtime model

```mermaid
flowchart LR
    src[*.razor + *.cs] --> compiler[Razor compiler<br/>+ C# compiler]
    compiler --> dll[Kyberware.Web.Client.dll<br/>+ runtime DLLs]
    dll --> wasm[Brotli-komprimovaný<br/>WASM bundle]
    wasm --> host[Kyberware.Web wwwroot]
    host -- statické súbory --> browser[Prehliadač]
    browser --> dotnet[Mono WASM runtime<br/>v prehliadači]
    dotnet --> komponenty[Razor komponenty]
```

Po prvom načítaní si prehliadač stiahne celý runtime + assembly. Ďalšie navigácie už netriggerujú celý reload — `<Router>` zmení URL bez postbacku.

## Komunikácia s backendom

```mermaid
flowchart TB
    subgraph WASM[Blazor WebAssembly]
        UI[Razor komponent]
        Svc[Typovaný service<br/>napr. IConfigurationClient]
        HTTP[HttpClient]
    end
    UI --> Svc
    Svc --> HTTP
    HTTP -- /api/admin/* --> WebHost[Kyberware.Web]
    HTTP -- /api/* --> ApiHost[Kyberware.Api]
```

Default `HttpClient` má `BaseAddress` na hostiteľa (`Kyberware.Web`). Pomenovaný klient `Kyberware.Api` ukazuje na samostatné API (URL z `wwwroot/appsettings.json` cez `ApiBaseUrl` kľúč).

## Ďalej

- [Routing](routing.md) — ako fungujú stránky a `<NavLink>`.
- [Komponenty](components.md) — princípy Razor komponentov v projekte.
- [Štýly](styling.md) — vlastný CSS systém (`kw-` triedy), design tokeny.
