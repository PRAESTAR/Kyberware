namespace Kyberware.Domain.Localization;

/// <summary>
/// Generický preklad — UI string / systémový text identifikovaný <see cref="ResourceKey"/>
/// pre daný <see cref="LanguageCode"/>. Vhodné pre **UI labely a systémové texty**.
/// </summary>
/// <remarks>
/// Pre **obsahové entity** (článok, produkt…) sa použije vzor „entita + <c>*Translation</c>"
/// (samostatná prekladová tabuľka s FK na entitu + jazyk) — silnejšia integrita a typovosť.
/// Viď [hybrid i18n] v <c>docs/data/ms-sql.md</c>.
/// </remarks>
public sealed class LocalizedText
{
    /// <summary>Surrogate PK.</summary>
    public int Id { get; set; }

    /// <summary>Kľúč zdroja (napr. <c>App.Title</c>, <c>Nav.Home</c>).</summary>
    public string ResourceKey { get; set; } = string.Empty;

    /// <summary>Kód jazyka (FK na <see cref="Language"/>).</summary>
    public string LanguageCode { get; set; } = string.Empty;

    /// <summary>Preložená hodnota.</summary>
    public string Value { get; set; } = string.Empty;
}
