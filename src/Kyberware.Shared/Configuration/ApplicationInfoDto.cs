namespace Kyberware.Shared.Configuration;

/// <summary>
/// Odpoveď endpointu <c>/api/v1/admin/info</c> — verzia, build a základné runtime info.
/// </summary>
/// <param name="Application">Názov aplikácie (<c>Application:Name</c> v configu).</param>
/// <param name="Environment">Bežiace prostredie (Development/Production).</param>
/// <param name="Version">Verzia platformy (SemVer, z <c>BuildInfo</c>).</param>
/// <param name="Commit">Krátky git commit hash buildu.</param>
/// <param name="BuiltUtc">Čas buildu (UTC), ak je k dispozícii.</param>
/// <param name="AuthenticationEnabled">Či je zapnutá Entra autentifikácia.</param>
/// <param name="ServerTimeUtc">Aktuálny čas servera (UTC) v momente volania.</param>
/// <param name="MinSupportedClientVersion">
/// Minimálna podporovaná verzia natívneho klienta (desktop/mobil, ADR-0019 bod 4); <c>null</c>
/// keď kontrola kompatibility nie je nastavená (<c>Client:MinSupportedVersion</c> v configu).
/// </param>
public sealed record ApplicationInfoDto(
    string Application,
    string Environment,
    string Version,
    string Commit,
    DateTimeOffset? BuiltUtc,
    bool AuthenticationEnabled,
    DateTimeOffset ServerTimeUtc,
    string? MinSupportedClientVersion);
