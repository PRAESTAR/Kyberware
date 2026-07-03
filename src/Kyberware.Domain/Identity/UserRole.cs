namespace Kyberware.Domain.Identity;

/// <summary>
/// Rola používateľa. Zatiaľ existuje len <see cref="SuperAdmin"/> — každý, kto sa prihlási cez
/// Entra SSO, ovláda celý systém (interný nástroj, rozhodnutie ADR-0018). Granulárne roly
/// (napr. čitateľ, správca modulu) sa doplnia, keď pribudnú externí používatelia.
/// V DB sa ukladá ako text (čitateľné pri manuálnej správe dát).
/// </summary>
public enum UserRole
{
    /// <summary>Root — plný prístup ku všetkému vrátane administrácie.</summary>
    SuperAdmin = 0,
}
