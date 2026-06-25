namespace Kyberware.Core.Mcp;

/// <summary>Správanie pri zlyhaní samotného MCP (ADR-0014 — lekcia z Red Queen).</summary>
public enum McpFailMode
{
    /// <summary>Fail-open — pri zlyhaní MCP systém beží ďalej (default, + hlučný alert).</summary>
    Open = 0,

    /// <summary>Fail-closed — pri zlyhaní MCP request neprejde (paranoidný režim).</summary>
    Closed = 1,
}
