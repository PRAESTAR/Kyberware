using Microsoft.Extensions.Options;

namespace Kyberware.Core.Mcp;

/// <summary>
/// Jadro MCP (fázy F1–F4): pozoruje signály, skóruje pravidlami (F2), vedie baseline (F3) a cez
/// behaviorálny detektor (F4) eskaluje na <see cref="McpAction.Throttle"/> / <see cref="McpAction.Block"/>.
/// V <see cref="McpMode.Passive"/> **nikdy nezasahuje** (dry-run, len odporúča); v
/// <see cref="McpMode.Active"/> aplikuje **reverzibilné** soft/hard akcie. **Nezvratné** akcie
/// (lockdown) sa nikdy neaplikujú automaticky — len cez human-in-the-loop. Pri <see cref="McpMode.Off"/> no-op.
/// </summary>
public sealed class PassiveMcpGovernor : IMcpGovernor
{
    private readonly IMcpAuditSink _auditSink;
    private readonly McpRuleEngine _ruleEngine;
    private readonly IMcpBaselineStore _baselineStore;
    private readonly IMcpBehavioralDetector _behavioralDetector;

    public PassiveMcpGovernor(
        IOptions<McpOptions> options,
        IMcpAuditSink auditSink,
        McpRuleEngine ruleEngine,
        IMcpBaselineStore baselineStore,
        IMcpBehavioralDetector behavioralDetector)
    {
        ArgumentNullException.ThrowIfNull(options);
        _auditSink = auditSink ?? throw new ArgumentNullException(nameof(auditSink));
        _ruleEngine = ruleEngine ?? throw new ArgumentNullException(nameof(ruleEngine));
        _baselineStore = baselineStore ?? throw new ArgumentNullException(nameof(baselineStore));
        _behavioralDetector = behavioralDetector ?? throw new ArgumentNullException(nameof(behavioralDetector));
        Mode = options.Value.Mode;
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
        var recommended = _behavioralDetector.Evaluate(accumulatedRisk);
        if (recommended == McpAction.Allow)
        {
            return McpDecision.Allow;
        }

        // Human-in-the-loop: nezvratné akcie (lockdown) sa NIKDY neaplikujú automaticky — len navrhnú.
        // Reverzibilné (throttle/block) aplikuje Active; Passive je vždy dry-run (odporúčanie).
        var enforced = Mode == McpMode.Active && !McpActionPolicy.RequiresHumanApproval(recommended);
        var reason = $"Akumulované riziko {accumulatedRisk} → {recommended}";

        await _auditSink.RecordAsync(
            new McpSignal(
                DateTimeOffset.UtcNow,
                McpSeam.Edge,
                "SCREEN",
                enforced ? recommended.ToString() : $"would-{recommended}",
                accumulatedRisk,
                McpExecutionContext.CorrelationId,
                subjectKey,
                reason),
            cancellationToken).ConfigureAwait(false);

        return new McpDecision(!enforced, recommended, reason);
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

        // EvaluateAsync (OUT) nezasahuje — vynucovanie rieši ScreenAsync (IN) v Active.
        return McpDecision.Allow;
    }
}
