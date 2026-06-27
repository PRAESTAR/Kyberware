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

    /// <summary>Či je aktívny lockdown (control plane, ADR-0014) — jadro blokuje všetko mimo výnimiek.</summary>
    bool IsLockedDown { get; }

    /// <summary>
    /// **IN-fáza** (fáza F3) — pred spracovaním requestu skontroluje baseline subjektu. Ak subjekt
    /// prekročil prah akumulovaného rizika, odporučí soft throttle; v <see cref="McpMode.Active"/>
    /// ho aj **aplikuje** (<see cref="McpDecision.Allowed"/> = false), v Passive je to len odporúčanie.
    /// </summary>
    ValueTask<McpDecision> ScreenAsync(string? subjectKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// Pozoruje a vyhodnotí signál. Vo fáze F1 (Passive) ho zaznamená a vždy povolí; pri
    /// <see cref="McpMode.Off"/> je no-op (povolí bez záznamu).
    /// </summary>
    ValueTask<McpDecision> EvaluateAsync(McpSignal signal, CancellationToken cancellationToken = default);
}
