namespace Kyberware.Application.Abstractions;

/// <summary>
/// JIT (just-in-time) provisioning používateľov pri SSO logine (ADR-0018): pri prvom prihlásení
/// sa lokálny záznam založí, pri ďalších sa aktualizuje (e-mail/meno z Entra, čas posledného
/// loginu). Volá sa z OIDC eventu po validácii tokenu.
/// </summary>
public interface IUserProvisioningService
{
    /// <summary>
    /// Založí alebo aktualizuje používateľa podľa stabilného Entra object id.
    /// Nikdy neloguje PII (e-mail/meno) — GDPR.
    /// </summary>
    Task<UserProvisioningResult> UpsertOnLoginAsync(
        Guid entraObjectId,
        string email,
        string displayName,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Výsledok provisioningu: interné Id a stav konta. Deaktivovaný používateľ
/// (<see cref="IsActive"/> = false) sa nesmie prihlásiť — volajúci login odmietne.
/// </summary>
public sealed record UserProvisioningResult(Guid UserId, bool IsActive, bool WasCreated);
