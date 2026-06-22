# Konvencie projektu

## Štýl C# kódu

Riadime sa nastaveniami v `.editorconfig`:

- **`crlf`** line endings (Windows-first projekt).
- **`utf-8`** encoding.
- **4 medzery** indent v `*.cs`.
- **2 medzery** indent v `*.json`, `*.csproj`, `*.props`, `*.yml`.
- **`var`** preferujeme tam, kde je typ zrejmý.
- **File-scoped namespaces** (`namespace Foo;`) — povinné v C# 10+.
- **Expression-bodied** members ak sa zmestia na jeden riadok.
- **`sealed` triedy** — pre všetky neabstraktné triedy ktoré sa nededí.

## TreatWarningsAsErrors

V `Directory.Build.props`:

```xml
<TreatWarningsAsErrors>true</TreatWarningsAsErrors>
<WarningsNotAsErrors />
<WarningsNotAsErrors>NU1701;CS1591</WarningsNotAsErrors>
```

- `CS1591` (chýbajúci XML komentár) je **warning**, nie error — pre rýchlejší vývoj.
- Ostatné warningy sa **musia** opraviť pred mergeom.

## XML komentáre

Verejné API metódy a triedy v `Domain` a `Application` musia mať `///` komentáre.

```csharp
/// <summary>
/// Vytvorí novú integráciu s validáciou invariantov.
/// </summary>
/// <param name="name">Unikátny názov integrácie.</param>
/// <param name="endpointUrl">Absolútna URL koncového bodu partnera.</param>
public static Integration Create(string name, string endpointUrl) { ... }
```

!!! warning "Pozor na `<T>` v komentári"
    XML parser interpretuje `<T>` ako tag. Použi `&lt;T&gt;`, `<c>Result&lt;T&gt;</c>` alebo `<see cref="Result{T}"/>`.

## Pomenovanie

| Typ | Vzor | Príklad |
| --- | --- | --- |
| Trieda | `PascalCase` | `IntegrationRepository` |
| Interface | `IPascalCase` | `IIntegrationRepository` |
| Metóda | `PascalCase` | `GetByIdAsync` |
| Privátne pole | `_camelCase` | `_logger` |
| Lokálna premenná | `camelCase` | `var sapClient` |
| Konštanta | `PascalCase` | `MaxRetryCount` |
| Async metóda | suffix `Async` | `SaveAsync` |
| Boolean property | `Is*`, `Has*`, `Can*` | `IsActive` |

## Štruktúra súborov

- **Jeden typ na súbor** s rovnakým menom (`IntegrationRepository.cs` má `IntegrationRepository`).
- **Adresáre = namespacy**. Súbor v `Persistence/Sql/` má namespace `Kyberware.Infrastructure.Persistence.Sql`.

## Razor / Blazor

- **PascalCase** názvy komponentov (`MainLayout.razor`, `KyberwareCard.razor`).
- **`@code` blok** dolu.
- **`Dispose`** ak komponent vlastní `CancellationTokenSource`, event handler-y alebo JS objekty.
- **`[Parameter]`** s `[EditorRequired]` ak je povinný.

## DI conventions

- **Singleton** — bezstavové služby a infrastructure klienti (Mongo).
- **Scoped** — request-scoped (DbContext, command handlers, ConfigurationClient v WASM).
- **Transient** — minimálne, len ak treba čerstvú inštanciu.

V WASM je všetko **Scoped** podľa lifetime používateľského sessionu.

## Testy

- Názov triedy: `<TypeUnderTest>Tests`.
- Názov metódy: `MethodName_ScenarioOrInput_ExpectedOutcome`.
- **AAA** pattern (Arrange / Act / Assert).
- **FluentAssertions** namiesto `Assert.*`.

```csharp
[Fact]
public void Create_WithEmptyName_ThrowsArgumentException()
{
    // Arrange
    Action act = () => Integration.Create("", "https://x");

    // Act + Assert
    act.Should().Throw<ArgumentException>();
}
```

## Commity

- **Imperatívny tón** (`add`, `fix`, `update`, **nie** `added`, `fixes`).
- **Cieľ namiesto detailu**: prečo, nie čo (čo je v diff-e).
- **Conventional Commits**: `feat:`, `fix:`, `chore:`, `docs:`, `test:`, `refactor:`, `build:`.

```
feat: pridať Integration agregát s validáciou EndpointUrl

Implementuje use-case CreateIntegration z Application vrstvy.
Validácia cez FluentValidation, perzistencia cez EfRepository.
```

## Code review checklist

- [ ] Build prechádza s 0 warningmi.
- [ ] Testy zelené.
- [ ] Žiaden `Console.WriteLine` ani `// TODO` bez issue čísla.
- [ ] Žiadne committed credential-y.
- [ ] Public API má XML komentáre.
- [ ] Nové konvencie zachytené v tomto dokumente.
