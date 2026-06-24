namespace Kyberware.Shared.Configuration;

/// <summary>
/// Odpoveď endpointu <c>/api/admin/info</c> — verzia, build a základné runtime info.
/// </summary>
public sealed record ApplicationInfoDto(
    string Application,
    string Environment,
    string Version,
    string Commit,
    DateTimeOffset? BuiltUtc,
    bool AuthenticationEnabled,
    DateTimeOffset ServerTimeUtc);
