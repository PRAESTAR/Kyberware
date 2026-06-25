using Microsoft.Extensions.Options;

namespace Kyberware.Core.Mcp;

/// <summary>
/// Štatistický behaviorálny detektor (fáza F4) — prahová eskalácia podľa akumulovaného rizika
/// subjektu: pod <see cref="McpOptions.SoftActionThreshold"/> povolí, nad ním odporučí
/// <see cref="McpAction.Throttle"/>, a nad <see cref="McpOptions.BlockThreshold"/>
/// <see cref="McpAction.Block"/> (reverzibilný, per-subjekt). **Nikdy neeskaluje na lockdown.**
/// </summary>
public sealed class StatisticalBehavioralDetector : IMcpBehavioralDetector
{
    private readonly int _softThreshold;
    private readonly int _blockThreshold;

    public StatisticalBehavioralDetector(IOptions<McpOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        _softThreshold = options.Value.SoftActionThreshold;
        _blockThreshold = options.Value.BlockThreshold;
    }

    public McpAction Evaluate(int accumulatedRisk)
    {
        if (accumulatedRisk >= _blockThreshold)
        {
            return McpAction.Block;
        }

        if (accumulatedRisk >= _softThreshold)
        {
            return McpAction.Throttle;
        }

        return McpAction.Allow;
    }
}
