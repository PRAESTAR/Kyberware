namespace Kyberware.Domain.Identity;

/// <summary>
/// Preferovaná téma UI používateľa. <see cref="System"/> = riadi sa nastavením zariadenia
/// (prefers-color-scheme). V DB sa ukladá ako text.
/// </summary>
public enum UiTheme
{
    /// <summary>Podľa systému používateľa (default).</summary>
    System = 0,

    /// <summary>Svetlá téma (deň).</summary>
    Light = 1,

    /// <summary>Tmavá téma (noc).</summary>
    Dark = 2,
}
