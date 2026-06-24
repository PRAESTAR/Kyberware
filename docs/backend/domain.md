# Kyberware.Domain — doménová vrstva

Domain je **srdce aplikácie** — obsahuje entity, hodnotové objekty, doménové služby a invarianty. Je úmyselne **bez akýchkoľvek závislostí** mimo BCL aby sa mohla testovať bez infraštruktúry.

## Bázová entita

```csharp title="Common/Entity.cs"
public abstract class Entity
{
    protected Entity() => Id = Guid.NewGuid();
    protected Entity(Guid id) => Id = id;

    public Guid Id { get; protected set; }
    public DateTimeOffset CreatedAt { get; protected set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? UpdatedAt { get; protected set; }

    public override bool Equals(object? obj) =>
        obj is Entity other && other.GetType() == GetType() && other.Id == Id;
    public override int GetHashCode() => HashCode.Combine(GetType(), Id);
}
```

**Princípy:**

- Identita cez `Guid.NewGuid()` — žiadne database-generated identity (umožňuje stabilný `Id` pred `SaveChanges`).
- `protected set` — entity sa menia iba cez vlastné metódy (encapsulácia invariantov).
- `Equals` a `GetHashCode` cez `Id` — dve entity rovnakého typu sú rovnaké práve vtedy, keď majú rovnaký `Id`.

## Agregátne korene

`IAggregateRoot` je **marker interface** — nesie semantiku, že tento typ je vstupný bod pre svoj agregát.

```csharp title="Common/IAggregateRoot.cs"
public interface IAggregateRoot { }
```

Repozitár `IRepository<T>` pracuje **iba s agregátnymi koreňmi**:

```csharp
public interface IRepository<TAggregate>
    where TAggregate : Entity, IAggregateRoot
{
    Task<TAggregate?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task AddAsync(TAggregate entity, CancellationToken cancellationToken = default);
    Task UpdateAsync(TAggregate entity, CancellationToken cancellationToken = default);
    Task RemoveAsync(TAggregate entity, CancellationToken cancellationToken = default);
}
```

## Vzor: agregát `Integration`

(plánovaný)

```csharp title="Integrations/Integration.cs"
public sealed class Integration : Entity, IAggregateRoot
{
    private Integration() { } // pre EF Core

    public static Integration Create(string name, string endpointUrl)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Názov je povinný.", nameof(name));

        return new Integration
        {
            Name = name,
            EndpointUrl = endpointUrl,
        };
    }

    public string Name { get; private set; } = "";
    public string EndpointUrl { get; private set; } = "";
    public IntegrationStatus Status { get; private set; } = IntegrationStatus.Inactive;

    public void Activate()
    {
        if (Status == IntegrationStatus.Active) return;
        Status = IntegrationStatus.Active;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}

public enum IntegrationStatus { Inactive, Active, Suspended }
```

**Pravidlá:**

1. **Statická factory** (`Create`) — kontroluje invarianty pri konštrukcii.
2. **Privátny parameterless constructor** — len pre EF Core materializáciu.
3. **Mutácie cez metódy** (`Activate`), nikdy nie cez setter.
4. **Žiadne EF Core atribúty** v Domain — fluent API mapping je v Infrastructure (`IEntityTypeConfiguration<T>`).

## Hodnotové objekty (Value Objects)

Pre koncepty s rovnosťou cez hodnotu (nie cez ID) — napr. peniaze, email, adresa.

```csharp
public sealed record Email(string Value)
{
    public static Email Parse(string value)
    {
        if (!value.Contains('@'))
            throw new ArgumentException("Neplatný email.");
        return new Email(value.ToLowerInvariant());
    }
}
```

`record` automaticky implementuje value-based equality.

## Doménové výnimky

Pre **invariant violations** sa hádže výnimka — to nie je business chyba, ale programátorská chyba. Application vrstva to môže transformovať na `Result<T>`.

```csharp
public sealed class DomainException : Exception
{
    public DomainException(string message) : base(message) { }
}
```

## Žiadne závislosti

`Kyberware.Domain.csproj` nemá ani jeden `<PackageReference>`. Toto je úmyselné — kompiluje sa za zlomok sekundy a nemôže byť „znečistený" externými knižnicami.

## Ďalej

- [Application](application-layer.md) — kde sa volajú doménové metódy.
- [Tok dát](../architecture/data-flow.md) — kde Domain stojí v request flow.
