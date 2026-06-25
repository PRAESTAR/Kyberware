using Microsoft.Extensions.Options;

namespace Kyberware.Core.Mcp.Rules;

/// <summary>
/// Canary token (fáza F5) — výskyt **nastraženého** tokenu (fake credential/marker) v requeste znamená,
/// že niekto našiel a používa decoy → **maximálne riziko** (100). Tokeny z <see cref="McpOptions.CanaryTokens"/>.
/// </summary>
public sealed class CanaryRule : IMcpRule
{
    private readonly string[] _canaries;

    public CanaryRule(IOptions<McpOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        _canaries = options.Value.CanaryTokens;
    }

    public McpRuleVerdict Evaluate(McpSignal signal)
    {
        ArgumentNullException.ThrowIfNull(signal);

        foreach (var token in _canaries)
        {
            if (!string.IsNullOrEmpty(token) && signal.Action.Contains(token, StringComparison.Ordinal))
            {
                return new McpRuleVerdict(100, "Použitý canary token");
            }
        }

        return McpRuleVerdict.None;
    }
}
