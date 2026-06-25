using Microsoft.Extensions.Options;

namespace Kyberware.Core.Mcp;

/// <summary>
/// **Pasívne** jadro (fázy F1–F3): pozoruje signály, vyhodnotí pravidlá (F2), vedie baseline
/// subjektov a pri prekročení prahu **odporúča soft throttle** (F3). V <see cref="McpMode.Passive"/>
/// nikdy nezasahuje (dry-run); v <see cref="McpMode.Active"/> aplikuje soft odpovede. Pri
/// <see cref="McpMode.Off"/> je no-op. Hard block (lockdown) je fáza F4.
/// </summary>
public sealed class PassiveMcpGovernor : IMcpGovernor
{
    private readonly IMcpAuditSink _auditSink;
    private readonly McpRuleEngine _ruleEngine;
    private readonly IMcpBaselineStore _baselineStore;
    private readonly int _softActionThreshold;

    public PassiveMcpGovernor(
        IOptions<McpOptions> options,
        IMcpAuditSink auditSink,
        McpRuleEngine ruleEngine,
        IMcpBaselineStore baselineStore)
    {
        ArgumentNullException.ThrowIfNull(options);
        _auditSink = auditSink ?? throw new ArgumentNullException(nameof(auditSink));
        _ruleEngine = ruleEngine ?? throw new ArgumentNullException(nameof(ruleEngine));
        _baselineStore = baselineStore ?? throw new ArgumentNullException(nameof(baselineStore));
        Mode = options.Value.Mode;
        _softActionThreshold = options.Value.SoftActionThreshold;
    }

    public McpMode Mode { get; }

    public bool IsEnabled => Mode != McpMode.Off;

    public async ValueTask<McpDecision> ScreenAsync(string? subjectKey, CancellationToken cancellationToken = default)
    {
        if (!IsEnabled || string.IsNullOrEmpty(subjectKey))
        {
            return McpDecision.Allow;
        }

        var accumulatedRisk = _baselineStore.GetAccumulatedRisk(subjectKey);
        if (accumulatedRisk < _softActionThreshold)
        {
            return McpDecision.Allow;
        }

        // Subjekt prekročil baseline → soft throttle. Active aplikuje, Passive len odporúča (dry-run).
        var enforced = Mode == McpMode.Active;
        var reason = $"Akumulované riziko {accumulatedRisk} >= prah {_softActionThreshold}";

        await _auditSink.RecordAsync(
            new McpSignal(
                DateTimeOffset.UtcNow,
                McpSeam.Edge,
                "SCREEN",
                enforced ? "throttle" : "would-throttle",
                accumulatedRisk,
                McpExecutionContext.CorrelationId,
                subjectKey,
                reason),
            cancellationToken).ConfigureAwait(false);

        return McpDecision.Throttle(enforced, reason);
    }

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

        // F3: aktualizuj baseline subjektu o riziko tohto signálu.
        if (observed.RiskScore > 0 && !string.IsNullOrEmpty(observed.SubjectKey))
        {
            _baselineStore.Observe(observed.SubjectKey, observed.RiskScore);
        }

        // Pozoruje + skóruje + alertuje, ale NEBLOKUJE. Vynucovanie (block) je fáza F4.
        return McpDecision.Allow;
    }
}
