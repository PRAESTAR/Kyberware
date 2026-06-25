namespace Kyberware.Core.Mcp.Rules;

/// <summary>Odpoveď 401/403 — neúspešná autentifikácia/autorizácia (možné skenovanie). Mierne riziko.</summary>
public sealed class AuthProbeRule : IMcpRule
{
    public McpRuleVerdict Evaluate(McpSignal signal)
    {
        ArgumentNullException.ThrowIfNull(signal);

        return signal.Outcome is "401" or "403"
            ? new McpRuleVerdict(20, "Neúspešná autorizácia")
            : McpRuleVerdict.None;
    }
}
