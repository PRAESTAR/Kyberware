using Microsoft.Extensions.Options;

namespace Kyberware.Core.Mcp;

/// <summary>
/// **Pasívne** jadro (fázy F1–F2): pozoruje signály, **vyhodnotí pravidlá** (F2 rule engine) a
/// zaznamená/alertuje, ale **nikdy nezasahuje** (vždy <see cref="McpDecision.Allow"/>). Pri
/// <see cref="McpMode.Off"/> je no-op. Vynucovanie (block/lockdown) príde vo fáze F4.
/// </summary>
public sealed class PassiveMcpGovernor : IMcpGovernor
{
    private readonly IMcpAuditSink _auditSink;
    private readonly McpRuleEngine _ruleEngine;

    public PassiveMcpGovernor(IOptions<McpOptions> options, IMcpAuditSink auditSink, McpRuleEngine ruleEngine)
    {
        ArgumentNullException.ThrowIfNull(options);
        _auditSink = auditSink ?? throw new ArgumentNullException(nameof(auditSink));
        _ruleEngine = ruleEngine ?? throw new ArgumentNullException(nameof(ruleEngine));
        Mode = options.Value.Mode;
    }

    public McpMode Mode { get; }

    public bool IsEnabled => Mode != McpMode.Off;

    public async ValueTask<McpDecision> EvaluateAsync(McpSignal signal, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(signal);

        if (!IsEnabled)
        {
            return McpDecision.Allow;
        }

        // F2: vyhodnotí pravidlá a obohatí signál o riziko + dôvod (alert rieši sink podľa prahu).
        var verdict = _ruleEngine.Evaluate(signal);
        var observed = verdict.RiskScore > 0
            ? signal with { RiskScore = verdict.RiskScore, Reason = verdict.Reason }
            : signal;

        await _auditSink.RecordAsync(observed, cancellationToken).ConfigureAwait(false);

        // Pozoruje + skóruje + alertuje, ale NEBLOKUJE. Vynucovanie (block/lockdown) je fáza F4.
        return McpDecision.Allow;
    }
}
