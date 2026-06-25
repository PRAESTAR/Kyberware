using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Kyberware.Core.Mcp;

/// <summary>
/// Audit sink cez <see cref="ILogger"/> (Serilog v hostiteľoch). **Žiadne PII**. Pri rizikovom
/// skóre ≥ <see cref="McpOptions.AlertThreshold"/> loguje ako **alert** (Warning), inak Information.
/// </summary>
public sealed class LoggerMcpAuditSink : IMcpAuditSink
{
    private readonly ILogger<LoggerMcpAuditSink> _logger;
    private readonly int _alertThreshold;

    public LoggerMcpAuditSink(ILogger<LoggerMcpAuditSink> logger, IOptions<McpOptions> options)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        ArgumentNullException.ThrowIfNull(options);
        _alertThreshold = options.Value.AlertThreshold;
    }

    public ValueTask RecordAsync(McpSignal signal, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(signal);

        if (signal.RiskScore >= _alertThreshold)
        {
            _logger.LogWarning(
                "MCP ALERT {Seam} {Action} -> {Outcome} (risk {RiskScore}): {Reason}",
                signal.Seam, signal.Action, signal.Outcome, signal.RiskScore, signal.Reason);
        }
        else
        {
            _logger.LogInformation(
                "MCP {Seam} {Action} -> {Outcome} (risk {RiskScore})",
                signal.Seam, signal.Action, signal.Outcome, signal.RiskScore);
        }

        return ValueTask.CompletedTask;
    }
}
