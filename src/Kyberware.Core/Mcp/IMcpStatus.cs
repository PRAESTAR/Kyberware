namespace Kyberware.Core.Mcp;

/// <summary>Stav MCP pre dashboard (fáza F5) — počítadlá a posledné signály (bez PII).</summary>
public interface IMcpStatus
{
    /// <summary>Aktuálna snímka stavu.</summary>
    McpStatusSnapshot GetSnapshot();
}

/// <summary>Snímka stavu MCP — počítadlá + posledné signály.</summary>
public sealed record McpStatusSnapshot(long Total, long Alerts, IReadOnlyList<McpStatusEntry> Recent);

/// <summary>Položka posledných signálov (bez PII — žiadny subjekt/korelácia).</summary>
public sealed record McpStatusEntry(DateTimeOffset At, McpSeam Seam, string Action, string Outcome, int RiskScore);
