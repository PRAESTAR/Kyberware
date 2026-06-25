namespace Kyberware.Core.Mcp;

/// <summary>
/// Rozhodnutie jadra pre signál. Vo fáze F1 (Passive) je vždy <see cref="Allow"/> —
/// vynucovanie (block/lockdown) príde vo fáze F4 a vždy s human-in-the-loop pre nezvratné akcie.
/// </summary>
/// <param name="Allowed">Či sa operácia povolí.</param>
/// <param name="Reason">Dôvod pri zamietnutí (inak <c>null</c>).</param>
public sealed record McpDecision(bool Allowed, string? Reason)
{
    /// <summary>Povolené (default vo fáze F1).</summary>
    public static readonly McpDecision Allow = new(true, null);

    /// <summary>Zamietnuté s dôvodom (vyhradené pre fázu F4).</summary>
    public static McpDecision Block(string reason) => new(false, reason);
}
