using Kyberware.Shared.Common;
using Kyberware.Shared.Identity;

namespace Kyberware.Application.Abstractions;

/// <summary>
/// Administrácia používateľov (ADR-0018) pre admin API. Endpointy v hostiteľovi sú len tenké
/// HTTP adaptéry (doktrína „žiadna logika v endpointoch", viď docs/architecture/data-flow.md) —
/// dotazy a zápisy žijú za touto abstrakciou, implementácia v Infrastructure.
/// </summary>
public interface IUserAdminService
{
    /// <summary>
    /// Stránkovaný zoznam používateľov triedený podľa mena. Stránkovanie je povinné (ADR-0008);
    /// implementácia vstupy ohraničí (page ≥ 1, pageSize v bezpečnom rozsahu).
    /// </summary>
    Task<PagedResultDto<UserDto>> GetPageAsync(int page, int pageSize, CancellationToken cancellationToken);

    /// <summary>Aktivuje/deaktivuje používateľa. Vráti <c>false</c>, ak neexistuje.</summary>
    Task<bool> SetActiveAsync(Guid id, bool isActive, CancellationToken cancellationToken);

    /// <summary>Tvrdý výmaz (GDPR právo na vymazanie, ADR-0011). Vráti <c>false</c>, ak neexistuje.</summary>
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken);
}
