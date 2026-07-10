using Kyberware.Application.Abstractions;
using Kyberware.Infrastructure.Persistence.Sql;
using Kyberware.Shared.Common;
using Kyberware.Shared.Identity;
using Microsoft.EntityFrameworkCore;

namespace Kyberware.Infrastructure.Identity;

/// <summary>
/// Administrácia používateľov nad MS SQL (ADR-0018). Zoznam je povinne stránkovaný s clampom
/// (ADR-0008) a projekciou do DTO (žiadny change-tracker, žiadne N+1); aktivácia/deaktivácia
/// a výmaz idú set-based (<c>ExecuteUpdate</c>/<c>ExecuteDelete</c> — bez načítania entity).
/// </summary>
public sealed class UserAdminService : IUserAdminService
{
    private const int MaxPageSize = 100;

    private readonly KyberwareDbContext _db;
    private readonly IDateTimeProvider _clock;

    public UserAdminService(KyberwareDbContext db, IDateTimeProvider clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<PagedResultDto<UserDto>> GetPageAsync(
        int page, int pageSize, CancellationToken cancellationToken)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);

        // Triedenie kryje index IX_Users_DisplayName (klastrovaný kľúč Id je v ňom implicitne).
        var query = _db.Users.OrderBy(u => u.DisplayName).ThenBy(u => u.Id);
        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(u => new UserDto(
                u.Id,
                u.Email,
                u.DisplayName,
                u.Role.ToString(),
                u.IsActive,
                u.PreferredLanguage,
                u.PreferredTheme.ToString(),
                u.CreatedAtUtc,
                u.LastLoginAtUtc))
            .ToListAsync(cancellationToken);

        return new PagedResultDto<UserDto>(items, page, pageSize, total);
    }

    public async Task<bool> SetActiveAsync(Guid id, bool isActive, CancellationToken cancellationToken)
    {
        var now = _clock.UtcNow;
        var updated = await _db.Users
            .Where(u => u.Id == id)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(u => u.IsActive, isActive)
                    .SetProperty(u => u.UpdatedAtUtc, now),
                cancellationToken);

        return updated > 0;
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        // GDPR výmaz (právo na vymazanie): tvrdé odstránenie PII záznamu.
        var deleted = await _db.Users
            .Where(u => u.Id == id)
            .ExecuteDeleteAsync(cancellationToken);

        return deleted > 0;
    }
}
