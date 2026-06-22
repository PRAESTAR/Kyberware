# Routing v Blazor WASM

Klientske routovanie zaisťuje komponent `<Router>` v `App.razor`. Žiadne postbacky — URL sa mení v prehliadači cez History API.

## App.razor

```razor
<Router AppAssembly="@typeof(App).Assembly" NotFoundPage="typeof(Pages.NotFound)">
    <Found Context="routeData">
        <RouteView RouteData="@routeData" DefaultLayout="@typeof(MainLayout)" />
        <FocusOnNavigate RouteData="@routeData" Selector="h1" />
    </Found>
</Router>
```

- `AppAssembly` — z ktorej assembly hľadať `@page` smernice.
- `NotFoundPage` — stránka pre neznáme route.
- `DefaultLayout` — `MainLayout` ak komponent nemá vlastný `@layout`.
- `FocusOnNavigate` — accessibility: po prechode fokus prejde na `<h1>`.

## Definovanie route v stránke

```razor title="Pages/Home.razor"
@page "/"

<PageTitle>Kyberware — Prehľad</PageTitle>

<h1>Vitaj</h1>
```

```razor title="Pages/Configuration.razor"
@page "/configuration"

<PageTitle>Kyberware — Konfigurácia</PageTitle>
```

Route môže obsahovať parametre:

```razor title="Pages/Integration.razor"
@page "/integrations/{id:guid}"

@code {
    [Parameter] public Guid Id { get; set; }
}
```

## Prepínanie cez NavLink

V `Layout/NavMenu.razor`:

```razor
<NavLink class="navbar-item" ActiveClass="is-active" Match="NavLinkMatch.All" href="">
    Prehľad
</NavLink>
<NavLink class="navbar-item" ActiveClass="is-active" href="configuration">
    Konfigurácia
</NavLink>
```

- `Match="NavLinkMatch.All"` — len presne `/`. Bez tohto by aj `/configuration` aktivoval „Prehľad" lebo sa zhoduje prefixom.
- `ActiveClass` — vlastná trieda `is-active` (štýlovaná v `app.css`) pre vizuálnu indikáciu.

## Programová navigácia

```razor
@inject NavigationManager Nav

<button class="button is-link" @onclick="GoToConfig">Otvoriť konfiguráciu</button>

@code {
    private void GoToConfig() => Nav.NavigateTo("configuration");
}
```

`NavigationManager.NavigateTo` má voliteľný parameter `forceLoad: true` ak chceš obísť klientsky router (napr. pre prihlásenie).

## Fallback na index.html

Hostiteľ `Kyberware.Web` má v `Program.cs`:

```csharp
app.MapFallbackToFile("index.html");
```

To znamená, že **akýkoľvek** request, ktorý nezasiahne žiaden API endpoint ani statický súbor, vráti `index.html` — Blazor router potom prečíta URL a zobrazí správnu komponentu. Bez tohto by deep link (napr. `https://host/configuration`) vrátil 404.

## Štruktúra ciest v projekte

| URL | Komponent | Popis |
| --- | --- | --- |
| `/` | `Pages/Home.razor` | Úvodný prehľad |
| `/configuration` | `Pages/Configuration.razor` | Efektívna konfigurácia (filter, masking) |
| `/not-found` | `Pages/NotFound.razor` | 404 stránka (volá Router) |

Pri pridávaní novej stránky:

1. Vytvor `Pages/<Name>.razor` s `@page "/url"`.
2. Pridaj `<NavLink>` do `Layout/NavMenu.razor`.
3. Ak má vlastný layout, deklaruj `@layout MyLayout` na vrchu komponenty.
