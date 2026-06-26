namespace Kyberware.Core.Mcp;

/// <summary>
/// Runtime stav ovládania MCP (control plane, ADR-0014) — beh-time prepis režimu a **lockdown**.
/// Nastavuje ho control plane (mimo SSO, cez master heslo); jadro ho rešpektuje za behu.
/// </summary>
public interface IMcpControlState
{
    /// <summary>Beh-time prepis režimu (<c>null</c> = použiť config). Mení ho control plane.</summary>
    McpMode? ModeOverride { get; set; }

    /// <summary>Či je aktívny **lockdown** (nezvratná akcia potvrdená človekom) — jadro blokuje.</summary>
    bool IsLockedDown { get; set; }
}

/// <summary>In-memory implementácia control state (singleton, thread-safe).</summary>
public sealed class InMemoryMcpControlState : IMcpControlState
{
    private readonly object _gate = new();
    private McpMode? _modeOverride;
    private bool _lockedDown;

    public McpMode? ModeOverride
    {
        get { lock (_gate) { return _modeOverride; } }
        set { lock (_gate) { _modeOverride = value; } }
    }

    public bool IsLockedDown
    {
        get { lock (_gate) { return _lockedDown; } }
        set { lock (_gate) { _lockedDown = value; } }
    }
}
