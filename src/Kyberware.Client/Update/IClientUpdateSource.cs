namespace Kyberware.Client.Update;

/// <summary>
/// Zdroj aktualizácií klienta (ADR-0020). Abstrakcia nad konkrétnym mechanizmom (Velopack
/// v <c>Kyberware.Desktop</c>), aby bola logika update flow testovateľná bez MAUI/inštalácie.
/// </summary>
public interface IClientUpdateSource
{
    /// <summary>
    /// Či má zdroj zmysel — <c>false</c> pri behu mimo inštalácie (vývoj, <c>dotnet run</c>)
    /// alebo bez nakonfigurovaného update feedu. Vtedy sa update flow vôbec nespúšťa.
    /// </summary>
    bool IsSupported { get; }

    /// <summary>Zistí, či feed obsahuje novšiu verziu. Vráti jej označenie, alebo <c>null</c>.</summary>
    Task<string?> CheckForUpdateAsync(CancellationToken cancellationToken = default);

    /// <summary>Stiahne pripravenú aktualizáciu na pozadí (po úspešnom <see cref="CheckForUpdateAsync"/>).</summary>
    Task DownloadAsync(CancellationToken cancellationToken = default);

    /// <summary>Aplikuje stiahnutú aktualizáciu a reštartuje appku do novej verzie.</summary>
    void ApplyAndRestart();
}
