namespace Kyberware.Domain.Identity;

/// <summary>
/// Používateľ systému — **prvá PII entita** (GDPR, ADR-0011/ADR-0018): e-mail a meno sú osobné
/// údaje (žiadne PII v logoch, RoPA + retencia + výmaz). Záznam vzniká automaticky pri prvom
/// Microsoft Entra SSO logine (JIT provisioning); identita je kotvená na stabilný Entra object id
/// (claim <c>oid</c>), nie na e-mail (ten sa môže zmeniť).
/// </summary>
public sealed class User
{
    /// <summary>Interný identifikátor používateľa.</summary>
    public Guid Id { get; set; }

    /// <summary>Stabilný identifikátor v Microsoft Entra (claim <c>oid</c>). Unikátny.</summary>
    public Guid EntraObjectId { get; set; }

    /// <summary>PII — prihlasovací e-mail (UPN / preferred_username z Entra).</summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>PII — zobrazované meno z Entra.</summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>
    /// Rola v systéme. Zatiaľ dostáva každý prihlásený <see cref="UserRole.SuperAdmin"/>
    /// (root — ovláda všetko); granulárne roly prídu neskôr (ADR-0018).
    /// </summary>
    public UserRole Role { get; set; } = UserRole.SuperAdmin;

    /// <summary>Deaktivovaný používateľ sa nemôže prihlásiť (login sa odmietne pri SSO).</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>Preferovaný jazyk UI (BCP-47 kód, viaže sa na <c>Languages.Code</c>); null = default systému.</summary>
    public string? PreferredLanguage { get; set; }

    /// <summary>Preferovaná téma UI (deň/noc); default podľa systému používateľa.</summary>
    public UiTheme PreferredTheme { get; set; } = UiTheme.System;

    /// <summary>Čas založenia záznamu (UTC) — prvý login.</summary>
    public DateTimeOffset CreatedAtUtc { get; set; }

    /// <summary>Čas poslednej zmeny záznamu (UTC).</summary>
    public DateTimeOffset? UpdatedAtUtc { get; set; }

    /// <summary>Čas posledného prihlásenia (UTC).</summary>
    public DateTimeOffset? LastLoginAtUtc { get; set; }
}
