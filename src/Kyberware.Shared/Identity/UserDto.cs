namespace Kyberware.Shared.Identity;

/// <summary>
/// Používateľ pre admin UI (zoznam / detail). Obsahuje PII (e-mail, meno) — prenáša sa len
/// cez chránené admin API, nikdy sa neloguje.
/// </summary>
public sealed record UserDto(
    Guid Id,
    string Email,
    string DisplayName,
    string Role,
    bool IsActive,
    string? PreferredLanguage,
    string PreferredTheme,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? LastLoginAtUtc);
