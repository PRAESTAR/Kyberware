namespace Kyberware.Core.Mcp;

/// <summary>
/// Režim riadiaceho jadra MCP (ADR-0014). Prepína sa **len configom** (<c>Mcp:Mode</c>),
/// neskôr aj cez DB <c>Settings</c> — nie skladaním projektu.
/// </summary>
public enum McpMode
{
    /// <summary>Vypnuté — no-op pass-through, nulová réžia (edge seam sa ani nepridá).</summary>
    Off = 0,

    /// <summary>Pasívne — len pozoruje a zaznamenáva (dry-run), **nezasahuje**.</summary>
    Passive = 1,

    /// <summary>Aktívne — enforce (blokovanie). Vynucovanie príde vo fáze F4.</summary>
    Active = 2,
}
