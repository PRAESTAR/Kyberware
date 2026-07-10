using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Kyberware.Core.Mcp;

/// <summary>
/// Audit sink cez <see cref="ILogger"/> (Serilog v hostiteľoch). **Žiadne PII**.
/// </summary>
/// <remarks>
/// <para>
/// Úrovne (od najhlasnejšej):
/// <list type="bullet">
///   <item><b>Warning</b> — riziko ≥ <see cref="McpOptions.AlertThreshold"/> (alert, s dôvodom).</item>
///   <item><b>Information</b> — nenulové riziko pod prahom (pravidlo zabralo, ale nie je to alert).</item>
///   <item><b>Debug</b> — bežný request bez nálezu (riziko 0).</item>
/// </list>
/// </para>
/// <para>
/// Signál bez nálezu je zámerne <b>Debug</b>, nie Information: edge seam pozoruje **každý** request
/// a hostiteľ už jeden Information riadok na request píše cez <c>UseSerilogRequestLogging()</c>.
/// Dva synchrónne zápisy (console + rolling file) na request boli pri vysokej prevádzke dominantná
/// cena celého seamu a druhý riadok nenesie žiadnu informáciu navyše. Bezpečnostne relevantné
/// signály (riziko &gt; 0) sa logujú naďalej. Kto chce plnú stopu, zapne <c>Debug</c> pre
/// <c>Kyberware.Core.Mcp</c>; nezávisle od logov drží posledné signály <see cref="IMcpStatus"/>.
/// </para>
/// <para>
/// Správy sú generované zdrojovým generátorom (<see cref="LoggerMessageAttribute"/>) — bez
/// <c>params object[]</c> poľa a bez boxovania enumu/int na každom zázname.
/// </para>
/// </remarks>
public sealed partial class LoggerMcpAuditSink : IMcpAuditSink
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
            LogAlert(_logger, signal.Seam, signal.Action, signal.Outcome, signal.RiskScore, signal.Reason);
        }
        else if (signal.RiskScore > 0)
        {
            LogFinding(_logger, signal.Seam, signal.Action, signal.Outcome, signal.RiskScore);
        }
        else
        {
            LogObserved(_logger, signal.Seam, signal.Action, signal.Outcome, signal.RiskScore);
        }

        return ValueTask.CompletedTask;
    }

    [LoggerMessage(
        EventId = 1001,
        Level = LogLevel.Warning,
        Message = "MCP ALERT {Seam} {Action} -> {Outcome} (risk {RiskScore}): {Reason}")]
    private static partial void LogAlert(
        ILogger logger, McpSeam seam, string action, string outcome, int riskScore, string? reason);

    [LoggerMessage(
        EventId = 1002,
        Level = LogLevel.Information,
        Message = "MCP {Seam} {Action} -> {Outcome} (risk {RiskScore})")]
    private static partial void LogFinding(
        ILogger logger, McpSeam seam, string action, string outcome, int riskScore);

    [LoggerMessage(
        EventId = 1003,
        Level = LogLevel.Debug,
        Message = "MCP {Seam} {Action} -> {Outcome} (risk {RiskScore})")]
    private static partial void LogObserved(
        ILogger logger, McpSeam seam, string action, string outcome, int riskScore);
}
