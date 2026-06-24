using Kyberware.Domain.Common;

namespace Kyberware.Domain.Abstractions;

/// <summary>
/// Generická abstrakcia repozitára pre agregátne korene. Konkrétne implementácie sú v Infrastructure.
/// </summary>
public interface IRepository<TAggregate>
    where TAggregate : Entity, IAggregateRoot
{
    Task<TAggregate?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task AddAsync(TAggregate entity, CancellationToken cancellationToken = default);

    Task UpdateAsync(TAggregate entity, CancellationToken cancellationToken = default);

    Task RemoveAsync(TAggregate entity, CancellationToken cancellationToken = default);
}
