namespace Kyberware.Core.Mcp;

/// <summary>
/// Odporúčaná alebo aplikovaná akcia jadra. Fáza F3 zavádza **soft** odpovede
/// (<see cref="Throttle"/>, <see cref="StepUp"/>); **hard** <see cref="Block"/> je až fáza F4.
/// </summary>
public enum McpAction
{
    /// <summary>Povoliť (default).</summary>
    Allow = 0,

    /// <summary>Soft (F3) — spomalenie / odmietnutie ďalšieho requestu subjektu (429).</summary>
    Throttle = 1,

    /// <summary>Soft (F3) — vyžiadať re-auth/MFA (aplikuje sa až s auth challenge flow).</summary>
    StepUp = 2,

    /// <summary>Hard (F4) — zablokovať requesty subjektu (403, reverzibilné, per-subjekt).</summary>
    Block = 3,

    /// <summary>Nezvratné — systémový lockdown (read-only/kill). Len cez human-in-the-loop.</summary>
    Lockdown = 4,
}
