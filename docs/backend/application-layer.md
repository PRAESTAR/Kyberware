# Kyberware.Application — aplikačná vrstva

Application vrstva obsahuje **use-cases** — service operations, ktoré orchestrujú doménovú logiku a infraštruktúrne služby. Je to miesto, kde sa odohráva *„čo aplikácia robí"*, oddelené od *„kde to ukladá"* (Infrastructure) a *„prečo to robí"* (Domain).

## Štruktúra (zatiaľ minimálna)

```text
src/Kyberware.Application/
├── Abstractions/
│   └── IDateTimeProvider.cs    # testovateľný čas
├── DependencyInjection.cs       # AddKyberwareApplication()
└── (use-cases pribudnú sem ako adresáre podľa feature)
```

## Plánovaný layout pre rastúci projekt

```text
src/Kyberware.Application/
├── Abstractions/                # interfaces služieb (porty)
├── Common/                      # CommandResult, behaviors, pipeline
├── Integrations/                # feature: integrácie
│   ├── Commands/
│   │   ├── CreateIntegrationCommand.cs
│   │   └── CreateIntegrationCommandHandler.cs
│   ├── Queries/
│   │   ├── GetIntegrationByIdQuery.cs
│   │   └── GetIntegrationByIdQueryHandler.cs
│   ├── Validators/
│   │   └── CreateIntegrationCommandValidator.cs
│   └── Dto/
│       └── IntegrationDto.cs    # DTO (alebo v Kyberware.Shared ak ide do WASM)
└── Configuration/               # ďalšia feature
```

Každý feature má:

- **Commands** (príkazy meniace stav),
- **Queries** (čítania bez vedľajších efektov),
- **Validators** (FluentValidation pre command/query),
- **DTO** (response shape).

## Vzor: Command + Handler

```csharp title="CreateIntegrationCommand.cs"
public sealed record CreateIntegrationCommand(string Name, string EndpointUrl);
```

```csharp title="CreateIntegrationCommandHandler.cs"
public interface ICreateIntegrationCommand
{
    Task<Result<Guid>> ExecuteAsync(CreateIntegrationCommand cmd, CancellationToken ct);
}

public sealed class CreateIntegrationCommandHandler : ICreateIntegrationCommand
{
    private readonly IRepository<Integration> _repo;
    private readonly IValidator<CreateIntegrationCommand> _validator;

    public CreateIntegrationCommandHandler(
        IRepository<Integration> repo,
        IValidator<CreateIntegrationCommand> validator)
    {
        _repo = repo;
        _validator = validator;
    }

    public async Task<Result<Guid>> ExecuteAsync(CreateIntegrationCommand cmd, CancellationToken ct)
    {
        var validation = await _validator.ValidateAsync(cmd, ct);
        if (!validation.IsValid)
        {
            return Result<Guid>.Failure(AppError.Validation(validation.Errors[0].ErrorMessage));
        }

        var integration = Integration.Create(cmd.Name, cmd.EndpointUrl);
        await _repo.AddAsync(integration, ct);

        return Result<Guid>.Success(integration.Id);
    }
}
```

## Pravidlá

1. **Žiadne ASP.NET Core typy** — Application nesmie poznať `HttpContext`, `IActionResult`, atď.
2. **Žiadne EF Core typy** — Application nepozná `DbContext`. Pristupuje cez interfaces (`IRepository<T>`).
3. **Result pattern** — žiadne výnimky pre business chyby. Návratový typ je `Result<T>` z `Kyberware.Shared`.
4. **Mapovanie** — DTO sa budujú v Application (alebo cez Mapster `TypeAdapterConfig`). Domain entity nikdy neopustia Application vrstvu.
5. **CancellationToken** — všade.

## Validácia cez FluentValidation

```csharp title="CreateIntegrationCommandValidator.cs"
public sealed class CreateIntegrationCommandValidator : AbstractValidator<CreateIntegrationCommand>
{
    public CreateIntegrationCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.EndpointUrl)
            .NotEmpty()
            .Must(url => Uri.TryCreate(url, UriKind.Absolute, out _))
            .WithMessage("EndpointUrl musí byť absolútna URL.");
    }
}
```

Validátory sa registrujú automaticky v `AddKyberwareApplication()` cez `AddValidatorsFromAssemblyContaining(typeof(DependencyInjection))`.

## Mapovanie cez Mapster

Mapster je registrovaný v balíčkoch ale konfigurácia príde s prvými DTO:

```csharp
TypeAdapterConfig<Integration, IntegrationDto>.NewConfig()
    .Map(dest => dest.Url, src => src.EndpointUrl);
```

## Ďalej

- [Domain](domain.md) — pravidlá doménových entít.
- [Tok dát](../architecture/data-flow.md) — sequence diagram cez vrstvy.
