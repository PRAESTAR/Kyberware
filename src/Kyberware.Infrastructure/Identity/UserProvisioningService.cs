using Kyberware.Application.Abstractions;
using Kyberware.Domain.Identity;
using Kyberware.Infrastructure.Persistence.Sql;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Kyberware.Infrastructure.Identity;

/// <summary>
/// JIT provisioning nad MS SQL (ADR-0018). Loguje výhradne interné Id — **nikdy e-mail ani
/// meno** (PII, GDPR/ADR-0011). Prvý prihlásený aj každý ďalší dostáva rolu
/// <see cref="UserRole.SuperAdmin"/> (zatiaľ „každý je root", viď ADR-0018).
/// </summary>
public sealed class UserProvisioningService : IUserProvisioningService
{
    private readonly KyberwareDbContext _db;
    private readonly IDateTimeProvider _clock;
    private readonly ILogger<UserProvisioningService> _logger;

    public UserProvisioningService(
        KyberwareDbContext db,
        IDateTimeProvider clock,
        ILogger<UserProvisioningService> logger)
    {
        _db = db;
        _clock = clock;
        _logger = logger;
    }

    public async Task<UserProvisioningResult> UpsertOnLoginAsync(
        Guid entraObjectId,
        string email,
        string displayName,
        CancellationToken cancellationToken = default)
    {
        // Load-modify-save → explicitný AsTracking (default kontextu je NoTracking, ADR-0015).
        var user = await _db.Users
            .AsTracking()
            .SingleOrDefaultAsync(u => u.EntraObjectId == entraObjectId, cancellationToken);

        var now = _clock.UtcNow;

        if (user is null)
        {
            user = new User
            {
                Id = Guid.NewGuid(),
                EntraObjectId = entraObjectId,
                Email = email,
                DisplayName = displayName,
                Role = UserRole.SuperAdmin,
                IsActive = true,
                CreatedAtUtc = now,
                LastLoginAtUtc = now,
            };
            _db.Users.Add(user);
            try
            {
                await _db.SaveChangesAsync(cancellationToken);

                _logger.LogInformation("Používateľ {UserId} založený JIT provisioningom pri prvom SSO logine.", user.Id);
                return new UserProvisioningResult(user.Id, IsActive: true, WasCreated: true);
            }
            catch (DbUpdateException)
            {
                // Súbeh dvoch prvých loginov toho istého používateľa: unique index na EntraObjectId
                // pustil len jeden insert. Namiesto 500 pokračujeme update vetvou nad záznamom,
                // ktorý medzitým vložil súbežný request (ak DB reálne padá, SingleAsync to zhodí).
                _db.ChangeTracker.Clear();
                user = await _db.Users
                    .AsTracking()
                    .SingleAsync(u => u.EntraObjectId == entraObjectId, cancellationToken);
            }
        }

        // Deaktivované konto: nič neaktualizujeme, login odmietne volajúci.
        if (!user.IsActive)
        {
            _logger.LogWarning("Deaktivovaný používateľ {UserId} sa pokúsil prihlásiť.", user.Id);
            return new UserProvisioningResult(user.Id, IsActive: false, WasCreated: false);
        }

        // Entra je zdroj pravdy pre e-mail/meno — pri zmene sa preberú.
        if (!string.Equals(user.Email, email, StringComparison.Ordinal)
            || !string.Equals(user.DisplayName, displayName, StringComparison.Ordinal))
        {
            user.Email = email;
            user.DisplayName = displayName;
            user.UpdatedAtUtc = now;
        }

        user.LastLoginAtUtc = now;
        await _db.SaveChangesAsync(cancellationToken);

        return new UserProvisioningResult(user.Id, IsActive: true, WasCreated: false);
    }
}
