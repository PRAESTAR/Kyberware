# Razor komponenty — konvencie

Tento dokument popisuje, ako píšeme Razor komponenty v `Kyberware.Web.Client`.

## Základná štruktúra

```razor title="Pages/Configuration.razor (skrátené)"
@page "/configuration"
@inject IConfigurationClient ConfigurationClient
@implements IDisposable

<PageTitle>Kyberware — Konfigurácia</PageTitle>

<h1 class="title">Konfigurácia platformy</h1>

@if (_loading)
{
    <progress class="progress is-small is-info" max="100">načítavam…</progress>
}
else if (_view is not null)
{
    <!-- render -->
}

@code {
    private CancellationTokenSource? _cts;
    private ConfigurationViewDto? _view;
    private bool _loading = true;

    protected override async Task OnInitializedAsync()
    {
        _cts = new CancellationTokenSource();
        _view = await ConfigurationClient.GetAsync(_cts.Token);
        _loading = false;
    }

    public void Dispose()
    {
        _cts?.Cancel();
        _cts?.Dispose();
    }
}
```

## Pravidlá

### 1. Jeden komponent = jeden súbor

Razor komponent je `*.razor`. Code-behind cez `@code { ... }` bloku je default; partial class (`*.razor.cs`) používame iba ak komponent presahuje ~150 riadkov.

### 2. CancellationToken pri každom async volaní

Komponenty žijúce dlhšie majú vlastný `CancellationTokenSource` rušený v `Dispose`. To zabraňuje warningu *„Component is being disposed while async work is pending"*.

### 3. Žiadne `@inject HttpClient`

Vždy injektuj **typovaný klient** (`IConfigurationClient`, `IIntegrationClient`, ...). Surový `HttpClient` je len v Service vrstve.

```csharp title="src/Kyberware.Web.Client/Services/ConfigurationClient.cs"
public sealed class ConfigurationClient : IConfigurationClient
{
    private readonly HttpClient _http;
    public ConfigurationClient(HttpClient http) => _http = http;

    public Task<ConfigurationViewDto?> GetAsync(CancellationToken ct) =>
        _http.GetFromJsonAsync<ConfigurationViewDto>("api/admin/configuration", ct);
}
```

### 4. State v komponente, nie globálne

Pre malý admin nástroj nepotrebujeme Redux-like store. Stav je v komponente cez `private` polia. Ak vznikne potreba zdieľaného stavu, pridáme `Fluxor` alebo vlastný **scoped** service.

### 5. UI feedback pre dlhé operácie

Každé async volanie má **loading state** (`kw-progress`) a **error state** (`kw-alert kw-alert--danger`).

```razor
@if (_loading)
{
    <progress class="kw-progress" max="100">načítavam…</progress>
}
else if (_error is not null)
{
    <div class="kw-alert kw-alert--danger">
        <button class="kw-alert__close" @onclick="() => _error = null">×</button>
        @_error
    </div>
}
```

### 6. Pomenované parametre cez `[Parameter]`

```razor
<KyberwareCard Title="Integrácie" Icon="puzzle">
    Obsah karty
</KyberwareCard>
```

```razor title="Components/KyberwareCard.razor"
<div class="kw-card">
    <h2 class="kw-card__title">@Title</h2>
    @ChildContent
</div>

@code {
    [Parameter, EditorRequired] public string Title { get; set; } = "";
    [Parameter] public string? Icon { get; set; }
    [Parameter] public RenderFragment? ChildContent { get; set; }
}
```

### 7. Vlastné `kw-` triedy v `wwwroot/css/app.css`

Štýly používajú vlastné `kw-` triedy (žiadny CSS framework — viď [Štýly](styling.md)). Inline `style` atribúty používame iba ak musíme (napr. dynamické farby z dát). Komponentné scoped CSS (`.razor.css`) používame, ak komponent potrebuje izolované štýly.

## Lifecycle prehľad

| Metóda | Kedy bežne použiť |
| --- | --- |
| `OnInitialized` / `OnInitializedAsync` | Načítanie dát po vytvorení komponenty |
| `OnParametersSet` / `OnParametersSetAsync` | Reakcia na zmenu `[Parameter]` z rodiča |
| `OnAfterRender(bool firstRender)` | JS interop (po prvom rendrovaní) |
| `Dispose` | Cancel tokens, unsubscribe, cleanup JS objects |

Detail: [Blazor lifecycle dokumentácia](https://learn.microsoft.com/aspnet/core/blazor/components/lifecycle).
