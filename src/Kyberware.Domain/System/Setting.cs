namespace Kyberware.Domain.System;

/// <summary>
/// Runtime konfigurácia v databáze (key/value). **DB-driven** nastavenia (napr. GA4, default
/// jazyk); JSON config (<c>kyberware.json</c>) je seed/fallback. Pri inicializácii sa naseeduje
/// 1:1 s defaultmi z configu.
/// </summary>
public sealed class Setting
{
    /// <summary>Kľúč nastavenia (napr. <c>Analytics:Ga4:MeasurementId</c>).</summary>
    public string Key { get; set; } = string.Empty;

    /// <summary>Hodnota (textová; typ určuje konzument).</summary>
    public string? Value { get; set; }

    /// <summary>Kategória pre zoskupenie (napr. <c>Analytics</c>, <c>Localization</c>).</summary>
    public string Category { get; set; } = string.Empty;

    /// <summary>Čas poslednej zmeny (UTC).</summary>
    public DateTimeOffset UpdatedAtUtc { get; set; }
}
