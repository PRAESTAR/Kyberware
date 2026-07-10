using System.Buffers;
using Microsoft.Extensions.Options;

namespace Kyberware.Core.Mcp.Rules;

/// <summary>
/// Honeypot (fáza F5) — request na **decoy** cestu, ktorú legitímny klient nikdy nevolá, je
/// definitívne škodlivý → **maximálne riziko** (100). Cesty z <see cref="McpOptions.Honeypots"/>.
/// </summary>
/// <remarks>
/// Rovnaký vzor ako <see cref="SuspiciousPathRule"/>: jeden vektorizovaný prechod na hot pathe,
/// dohľadanie konkrétnej cesty až pri zásahu. <see cref="SearchValues{T}"/> sa stavia raz pri
/// štarte (pravidlo je singleton), nie na request.
/// </remarks>
public sealed class HoneypotRule : IMcpRule
{
    private readonly string[] _honeypots;
    private readonly SearchValues<string>? _search;

    public HoneypotRule(IOptions<McpOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);

        // Prázdne položky by SearchValues odmietol (a Contains("") je vždy true) — konfigurácia
        // s prázdnym reťazcom nesmie zapnúť honeypot na všetko.
        _honeypots = [.. options.Value.Honeypots.Where(static path => !string.IsNullOrEmpty(path))];
        _search = _honeypots.Length > 0
            ? SearchValues.Create(_honeypots, StringComparison.OrdinalIgnoreCase)
            : null;
    }

    public McpRuleVerdict Evaluate(McpSignal signal)
    {
        ArgumentNullException.ThrowIfNull(signal);

        if (_search is null || signal.Action.AsSpan().IndexOfAny(_search) < 0)
        {
            return McpRuleVerdict.None;
        }

        foreach (var path in _honeypots)
        {
            if (signal.Action.Contains(path, StringComparison.OrdinalIgnoreCase))
            {
                return new McpRuleVerdict(100, $"Honeypot zásah: '{path}'");
            }
        }

        return McpRuleVerdict.None;
    }
}
