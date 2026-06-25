namespace Kyberware.Core.Mcp.Rules;

/// <summary>Odpoveď 5xx môže indikovať pokus o zneužitie alebo nestabilitu — mierne riziko.</summary>
public sealed class ServerErrorRule : IMcpRule
{
    public McpRuleVerdict Evaluate(McpSignal signal)
    {
        ArgumentNullException.ThrowIfNull(signal);

        return signal.Outcome.StartsWith('5')
            ? new McpRuleVerdict(30, "Serverová chyba (5xx)")
            : McpRuleVerdict.None;
    }
}
