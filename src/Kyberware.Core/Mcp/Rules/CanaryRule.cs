using System.Buffers;
using Microsoft.Extensions.Options;

namespace Kyberware.Core.Mcp.Rules;

/// <summary>
/// Canary token (fáza F5) — výskyt **nastraženého** tokenu (fake credential/marker) v requeste znamená,
/// že niekto našiel a používa decoy → **maximálne riziko** (100). Tokeny z <see cref="McpOptions.CanaryTokens"/>.
/// </summary>
/// <remarks>
/// Porovnanie je zámerne <b>case-sensitive</b> (ordinal) — token je presný reťazec. Hot path je
/// jeden vektorizovaný prechod cez <see cref="SearchValues{T}"/> postavený raz pri štarte; dôvod
/// nálezu je konštantný, takže netreba dohľadávať, ktorý token to bol.
/// </remarks>
public sealed class CanaryRule : IMcpRule
{
    private readonly SearchValues<string>? _search;

    public CanaryRule(IOptions<McpOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);

        // Prázdny token by matchol každý request — vyhoď ho, rovnako ako to robila pôvodná slučka.
        var canaries = options.Value.CanaryTokens.Where(static token => !string.IsNullOrEmpty(token)).ToArray();
        _search = canaries.Length > 0 ? SearchValues.Create(canaries, StringComparison.Ordinal) : null;
    }

    public McpRuleVerdict Evaluate(McpSignal signal)
    {
        ArgumentNullException.ThrowIfNull(signal);

        return _search is not null && signal.Action.AsSpan().IndexOfAny(_search) >= 0
            ? new McpRuleVerdict(100, "Použitý canary token")
            : McpRuleVerdict.None;
    }
}
