using Microsoft.Extensions.Logging;

namespace Kyberware.Core.Mcp;

/// <summary>
/// Fáza F1 audit sink — štruktúrovaný záznam cez <see cref="ILogger"/> (Serilog v hostiteľoch).
/// **Žiadne PII** — loguje len seam, akciu, výsledok, skóre a koreláciu.
/// </summary>
public sealed class LoggerMcpAuditSink : IMcpAuditSink
{
    private readonly ILogger<LoggerMcpAuditSink> _logger;

    public LoggerMcpAuditSink(ILogger<LoggerMcpAuditSink> logger)
        => _logger = logger ?? throw new ArgumentNullException(nameof(logger));

    public ValueTask RecordAsync(McpSignal signal, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(signal);

        _logger.LogInformation(
            "MCP {Seam} {Action} -> {Outcome} (risk {RiskScore}, corr {CorrelationId})",
            signal.Seam, signal.Action, signal.Outcome, signal.RiskScore, signal.CorrelationId);

        return ValueTask.CompletedTask;
    }
}
