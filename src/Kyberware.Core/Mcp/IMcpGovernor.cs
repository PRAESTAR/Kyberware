namespace Kyberware.Core.Mcp;

/// <summary>
/// Riadiace jadro MCP (ADR-0014) — vyhodnocuje signály zo seamov a vracia rozhodnutie.
/// Votkané do jadra, **nie modul**; správanie riadi <see cref="McpMode"/> z configu.
/// </summary>
public interface IMcpGovernor
{
    /// <summary>Aktuálny režim (z configu pri štarte).</summary>
    McpMode Mode { get; }

    /// <summary>Či je MCP zapnuté (<see cref="Mode"/> != <see cref="McpMode.Off"/>).</summary>
    bool IsEnabled { get; }

    /// <summary>
    /// Pozoruje a vyhodnotí signál. Vo fáze F1 (Passive) ho zaznamená a vždy povolí; pri
    /// <see cref="McpMode.Off"/> je no-op (povolí bez záznamu).
    /// </summary>
    ValueTask<McpDecision> EvaluateAsync(McpSignal signal, CancellationToken cancellationToken = default);
}
