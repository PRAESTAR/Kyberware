namespace Kyberware.Core.Mcp;

/// <summary>
/// Rozhodnutie jadra pre signál — či sa operácia povolí a aká je odporúčaná/aplikovaná
/// <see cref="McpAction"/>. Soft odpovede (Throttle/StepUp) sú fáza F3; hard Block je F4
/// (vždy s human-in-the-loop pre nezvratné akcie).
/// </summary>
/// <param name="Allowed">Či sa operácia povolí (v Passive vždy <c>true</c> — dry-run).</param>
/// <param name="Action">Odporúčaná/aplikovaná akcia.</param>
/// <param name="Reason">Dôvod (inak <c>null</c>).</param>
public sealed record McpDecision(bool Allowed, McpAction Action, string? Reason)
{
    /// <summary>Povolené, bez akcie.</summary>
    public static readonly McpDecision Allow = new(true, McpAction.Allow, null);

    /// <summary>Soft throttle (F3). <paramref name="enforced"/> = či sa reálne aplikuje (Active).</summary>
    public static McpDecision Throttle(bool enforced, string reason) => new(!enforced, McpAction.Throttle, reason);

    /// <summary>Zamietnuté — hard block (vyhradené pre fázu F4).</summary>
    public static McpDecision Block(string reason) => new(false, McpAction.Block, reason);
}
