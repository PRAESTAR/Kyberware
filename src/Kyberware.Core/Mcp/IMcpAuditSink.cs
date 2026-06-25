namespace Kyberware.Core.Mcp;

/// <summary>
/// Cieľ pre **append-only** audit MCP signálov. Fáza F1 používa logger sink; MongoDB
/// (append-only, tamper-evident cez <c>Kyberware.Security</c>) pribudne ako ďalší sink.
/// </summary>
public interface IMcpAuditSink
{
    /// <summary>Zaznamená signál (bez PII).</summary>
    ValueTask RecordAsync(McpSignal signal, CancellationToken cancellationToken = default);
}
