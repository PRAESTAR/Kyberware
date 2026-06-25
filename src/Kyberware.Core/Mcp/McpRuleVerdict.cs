namespace Kyberware.Core.Mcp;

/// <summary>
/// Výsledok jedného pravidla (alebo agregácie) — príspevok k rizikovému skóre a dôvod.
/// </summary>
/// <param name="RiskScore">Rizikové skóre (0 = bez nálezu).</param>
/// <param name="Reason">Dôvod nálezu (bez PII), alebo <c>null</c>.</param>
public sealed record McpRuleVerdict(int RiskScore, string? Reason)
{
    /// <summary>Žiaden nález.</summary>
    public static readonly McpRuleVerdict None = new(0, null);
}
