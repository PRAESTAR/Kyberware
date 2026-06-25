using Microsoft.Extensions.Options;

namespace Kyberware.Core.Mcp.Rules;

/// <summary>
/// Honeypot (fáza F5) — request na **decoy** cestu, ktorú legitímny klient nikdy nevolá, je
/// definitívne škodlivý → **maximálne riziko** (100). Cesty z <see cref="McpOptions.Honeypots"/>.
/// </summary>
public sealed class HoneypotRule : IMcpRule
{
    private readonly string[] _honeypots;

    public HoneypotRule(IOptions<McpOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        _honeypots = options.Value.Honeypots;
    }

    public McpRuleVerdict Evaluate(McpSignal signal)
    {
        ArgumentNullException.ThrowIfNull(signal);

        foreach (var path in _honeypots)
        {
            if (!string.IsNullOrEmpty(path) && signal.Action.Contains(path, StringComparison.OrdinalIgnoreCase))
            {
                return new McpRuleVerdict(100, $"Honeypot zásah: '{path}'");
            }
        }

        return McpRuleVerdict.None;
    }
}
