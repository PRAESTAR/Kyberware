namespace Kyberware.Core.Mcp;

/// <summary>
/// Politika akcií MCP (ADR-0014, fáza F4). **Nezvratné** akcie (lockdown) vyžadujú
/// **human-in-the-loop** — MCP ich **nikdy neaplikuje automaticky**, len ich navrhne a počká na
/// potvrdenie cez control plane. Reverzibilné akcie (throttle, per-subjekt block) sa môžu aplikovať
/// automaticky v <see cref="McpMode.Active"/>.
/// </summary>
public static class McpActionPolicy
{
    /// <summary>Či akcia vyžaduje ľudské potvrdenie (nezvratná) a teda sa nikdy neaplikuje automaticky.</summary>
    public static bool RequiresHumanApproval(McpAction action) => action == McpAction.Lockdown;
}
