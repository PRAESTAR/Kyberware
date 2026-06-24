namespace Kyberware.Domain.Common;

/// <summary>
/// Bázová doménová entita identifikovaná globálnym identifikátorom.
/// </summary>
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
