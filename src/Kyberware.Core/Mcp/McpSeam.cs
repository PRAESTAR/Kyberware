namespace Kyberware.Core.Mcp;

/// <summary>Stykový bod (seam), z ktorého signál pre MCP prichádza (ADR-0014).</summary>
public enum McpSeam
{
    /// <summary>HTTP edge — middleware v <c>Kyberware.Hosting</c>.</summary>
    Edge = 0,

    /// <summary>Application — pipeline behavior okolo use-case (fáza neskôr).</summary>
    Application = 1,

    /// <summary>Dáta — EF Core / MongoDB interceptory (fáza neskôr).</summary>
    Data = 2,

    /// <summary>Systém — interné kontroly (napr. integrity self-check). (Fáza F5.)</summary>
    System = 3,
}
