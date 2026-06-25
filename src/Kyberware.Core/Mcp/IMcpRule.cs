namespace Kyberware.Core.Mcp;

/// <summary>
/// Detekčné pravidlo MCP (fáza F2). Stateless, **bez PII** — hodnotí jeden <see cref="McpSignal"/>
/// a vráti príspevok k riziku. Stavové/štatistické baseliny prídu vo fáze F3.
/// </summary>
public interface IMcpRule
{
    /// <summary>Vyhodnotí signál; <see cref="McpRuleVerdict.None"/> ak bez nálezu.</summary>
    McpRuleVerdict Evaluate(McpSignal signal);
}
