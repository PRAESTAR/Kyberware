using Microsoft.Extensions.Options;

namespace Kyberware.Core.Mcp;

/// <summary>
/// Jadro MCP (F1–F5 + control plane): pozoruje, skóruje pravidlami (F2), vedie baseline (F3) a
/// eskaluje cez behaviorálny detektor (F4). Režim je **beh-time prepnuteľný** (control plane), a pri
/// **lockdown** jadro blokuje (enforced) bez ohľadu na režim. V <see cref="McpMode.Passive"/> bez
/// lockdownu **nikdy nezasahuje** (dry-run); v <see cref="McpMode.Active"/> aplikuje reverzibilné
/// akcie; <see cref="McpMode.Off"/> = no-op. Nezvratný lockdown nastavuje len control plane (human-in-the-loop).
/// </summary>
public sealed class PassiveMcpGovernor : IMcpGovernor
{
    private readonly IMcpAuditSink _auditSink;
    private readonly McpRuleEngine _ruleEngine;
    private readonly IMcpBaselineStore _baselineStore;
    private readonly IMcpBehavioralDetector _behavioralDetector;
    private readonly IMcpControlState _controlState;
    private readonly McpMode _configMode;

    public PassiveMcpGovernor(
        IOptions<McpOptions> options,
        IMcpAuditSink auditSink,
        McpRuleEngine ruleEngine,
        IMcpBaselineStore baselineStore,
        IMcpBehavioralDetector behavioralDetector,
        IMcpControlState controlState)
    {
        ArgumentNullException.ThrowIfNull(options);
        _auditSink = auditSink ?? throw new ArgumentNullException(nameof(auditSink));
        _ruleEngine = ruleEngine ?? throw new ArgumentNullException(nameof(ruleEngine));
        _baselineStore = baselineStore ?? throw new ArgumentNullException(nameof(baselineStore));
        _behavioralDetector = behavioralDetector ?? throw new ArgumentNullException(nameof(behavioralDetector));
        _controlState = controlState ?? throw new ArgumentNullException(nameof(controlState));
        _configMode = options.Value.Mode;
    }

    public McpMode Mode => _controlState.ModeOverride ?? _configMode;

    public bool IsEnabled => Mode != McpMode.Off;

    public bool IsLockedDown => _controlState.IsLockedDown;

    public async ValueTask<McpDecision> ScreenAsync(string? subjectKey, CancellationToken cancellationToken = default)
    {
        // Lockdown (potvrdený človekom) → enforce block bez ohľadu na režim/subjekt.
        if (_controlState.IsLockedDown)
        {
            await _auditSink.RecordAsync(
                new McpSignal(
                    DateTimeOffset.UtcNow, McpSeam.System, "LOCKDOWN", "block", 100,
                    McpExecutionContext.CorrelationId, subjectKey, "Aktívny lockdown"),
                cancellationToken).ConfigureAwait(false);

            return new McpDecision(false, McpAction.Block, "Aktívny lockdown");
        }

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

        // Reverzibilné akcie aplikuje Active; Passive je dry-run (odporúčanie). Nezvratné nikdy auto.
        var enforced = Mode == McpMode.Active && !McpActionPolicy.RequiresHumanApproval(recommended);
        var reason = $"Akumulované riziko {accumulatedRisk} → {recommended}";

        await _auditSink.RecordAsync(
            new McpSignal(
                DateTimeOffset.UtcNow, McpSeam.Edge,
                "SCREEN", enforced ? recommended.ToString() : $"would-{recommended}",
                accumulatedRisk, McpExecutionContext.CorrelationId, subjectKey, reason),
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

        var verdict = _ruleEngine.Evaluate(signal);
        var observed = verdict.RiskScore > 0
            ? signal with { RiskScore = verdict.RiskScore, Reason = verdict.Reason }
            : signal;

        await _auditSink.RecordAsync(observed, cancellationToken).ConfigureAwait(false);

        if (observed.RiskScore > 0 && !string.IsNullOrEmpty(observed.SubjectKey))
        {
            _baselineStore.Observe(observed.SubjectKey, observed.RiskScore);
        }

        return McpDecision.Allow;
    }
}
