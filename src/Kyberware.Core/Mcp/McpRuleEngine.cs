namespace Kyberware.Core.Mcp;

/// <summary>
/// Spustí všetky registrované <see cref="IMcpRule"/> nad signálom a **agreguje** riziko
/// (súčet, strop 100) a dôvody. Fáza F2.
/// </summary>
public sealed class McpRuleEngine
{
    private readonly IReadOnlyList<IMcpRule> _rules;

    public McpRuleEngine(IEnumerable<IMcpRule> rules)
    {
        ArgumentNullException.ThrowIfNull(rules);
        _rules = rules.ToArray();
    }

    /// <summary>Vyhodnotí signál všetkými pravidlami a vráti agregovaný verdikt.</summary>
    public McpRuleVerdict Evaluate(McpSignal signal)
    {
        ArgumentNullException.ThrowIfNull(signal);

        var risk = 0;
        List<string>? reasons = null;

        foreach (var rule in _rules)
        {
            var verdict = rule.Evaluate(signal);
            if (verdict.RiskScore <= 0)
            {
                continue;
            }

            risk += verdict.RiskScore;
            if (verdict.Reason is not null)
            {
                (reasons ??= []).Add(verdict.Reason);
            }
        }

        return risk == 0
            ? McpRuleVerdict.None
            : new McpRuleVerdict(Math.Min(risk, 100), reasons is null ? null : string.Join("; ", reasons));
    }
}
