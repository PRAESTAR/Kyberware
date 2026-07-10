using Kyberware.Infrastructure.Persistence.Sql;
using Kyberware.Shared.Common;
using Kyberware.Shared.Identity;
using Microsoft.EntityFrameworkCore;

namespace Kyberware.Api.Endpoints;

/// <summary>
/// Administrácia používateľov (ADR-0018). Obsahuje PII → prístup riadi hostiteľ na úrovni
/// diagnostickej skupiny (<c>Program.cs</c>): za loginom keď je auth zapnutá; v Development
/// bez auth anonymne; v produkcii bez auth sa nemapuje. Zoznam je povinne stránkovaný (ADR-0008);
/// DELETE je tvrdý výmaz pre GDPR právo na vymazanie (ADR-0011).
/// </summary>
public static class AdminUsersEndpoints
{
    private const int MaxPageSize = 100;

    public static IEndpointRouteBuilder MapAdminUsersEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/users").WithTags("admin", "users");

        group.MapGet("/", async (KyberwareDbContext db, CancellationToken cancellationToken, int page = 1, int pageSize = 25) =>
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 1, MaxPageSize);

            var query = db.Users.OrderBy(u => u.DisplayName).ThenBy(u => u.Id);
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

            return Results.Ok(new PagedResultDto<UserDto>(items, page, pageSize, total));
        })
        .WithName("GetUsers")
        .WithDescription("Stránkovaný zoznam používateľov (PII — len pre administráciu).");

        group.MapPost("/{id:guid}/deactivate", (Guid id, KyberwareDbContext db, CancellationToken cancellationToken) =>
            SetActiveAsync(db, id, isActive: false, cancellationToken))
        .WithName("DeactivateUser")
        .WithDescription("Deaktivuje používateľa — pri ďalšom SSO logine bude odmietnutý.");

        group.MapPost("/{id:guid}/activate", (Guid id, KyberwareDbContext db, CancellationToken cancellationToken) =>
            SetActiveAsync(db, id, isActive: true, cancellationToken))
        .WithName("ActivateUser")
        .WithDescription("Znovu aktivuje deaktivovaného používateľa.");

        group.MapDelete("/{id:guid}", async (Guid id, KyberwareDbContext db, CancellationToken cancellationToken) =>
        {
            // GDPR výmaz (právo na vymazanie): tvrdé odstránenie PII záznamu.
            var deleted = await db.Users.Where(u => u.Id == id).ExecuteDeleteAsync(cancellationToken);
            return deleted > 0 ? Results.NoContent() : Results.NotFound();
        })
        .WithName("DeleteUser")
        .WithDescription("Tvrdý výmaz používateľa (GDPR právo na vymazanie).");

        return app;
    }

    private static async Task<IResult> SetActiveAsync(
        KyberwareDbContext db, Guid id, bool isActive, CancellationToken cancellationToken)
    {
        var updated = await db.Users
            .Where(u => u.Id == id)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(u => u.IsActive, isActive)
                    .SetProperty(u => u.UpdatedAtUtc, DateTimeOffset.UtcNow),
                cancellationToken);

        return updated > 0 ? Results.NoContent() : Results.NotFound();
    }
}
