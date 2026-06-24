namespace Kyberware.Shared.Configuration;

/// <summary>
/// DTO pre prenos jedného záznamu konfigurácie z Kyberware.Web do Blazor WASM klienta.
/// Citlivé hodnoty sú maskované na strane servera pred odoslaním.
/// </summary>
public sealed record ConfigurationEntryDto(string Key, string Value);

/// <summary>
/// Obal pre celý prehľad konfigurácie (vrátane meta informácií).
/// </summary>
public sealed record ConfigurationViewDto(
    string EnvironmentName,
    string ApplicationName,
    DateTimeOffset GeneratedAt,
    IReadOnlyList<ConfigurationEntryDto> Entries);
