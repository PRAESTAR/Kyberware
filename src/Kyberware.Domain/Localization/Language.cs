namespace Kyberware.Domain.Localization;

/// <summary>
/// Podporovaný jazyk používateľského rozhrania / obsahu. Kód je BCP-47 / ISO 639-1
/// (napr. <c>sk</c>, <c>en</c>). Pri inicializácii sa naseeduje <c>sk</c> (default) a <c>en</c>.
/// </summary>
public sealed class Language
{
    /// <summary>Kód jazyka (PK), napr. <c>sk</c>, <c>en</c>, <c>de</c>.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Natívny názov (napr. „Slovenčina").</summary>
    public string NativeName { get; set; } = string.Empty;

    /// <summary>Anglický názov (napr. „Slovak").</summary>
    public string EnglishName { get; set; } = string.Empty;

    /// <summary>Predvolený jazyk systému (práve jeden).</summary>
    public bool IsDefault { get; set; }

    /// <summary>Či je jazyk aktívny (ponúkaný používateľom).</summary>
    public bool IsActive { get; set; }

    /// <summary>Poradie zobrazenia.</summary>
    public int SortOrder { get; set; }
}
