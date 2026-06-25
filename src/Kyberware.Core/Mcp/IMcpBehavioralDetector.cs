namespace Kyberware.Core.Mcp;

/// <summary>
/// Behaviorálny detektor (fáza F4) — z baseline subjektu odporučí eskaláciu akcie
/// (<see cref="McpAction.Allow"/> / <see cref="McpAction.Throttle"/> / <see cref="McpAction.Block"/>).
/// </summary>
/// <remarks>
/// Toto je **seam pre ML.NET**: predvolená implementácia je štatistická
/// (<see cref="StatisticalBehavioralDetector"/>); ML.NET behaviorálny model (pure-managed, Server 2019)
/// sa zapojí, keď budú reálne dáta na tréning — ako samostatné rozhodnutie kvôli váhe závislosti.
/// Detektor **nikdy** neeskaluje na nezvratné akcie (lockdown) — tie sú len cez human-in-the-loop.
/// </remarks>
public interface IMcpBehavioralDetector
{
    /// <summary>Odporúčaná eskalácia pre subjekt s daným akumulovaným rizikom.</summary>
    McpAction Evaluate(int accumulatedRisk);
}
