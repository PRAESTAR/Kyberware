using FluentAssertions;
using Kyberware.Core.Mcp;
using Kyberware.Core.Mcp.Rules;
using Microsoft.Extensions.Options;
using NSubstitute;

namespace Kyberware.UnitTests.Mcp;

/// <summary>
/// Pasívne jadro (F1–F3): pozoruje, skóruje pravidlami (F2) a podľa baseline odporúča/aplikuje
/// soft throttle (F3). Passive nikdy nevynucuje; Active aplikuje soft odpovede; Off = no-op.
/// </summary>
public sealed class PassiveMcpGovernorTests
{
    private static McpSignal Signal(string action = "GET /api/admin/health", string outcome = "200", string? subjectKey = null) =>
        new(DateTimeOffset.UtcNow, McpSeam.Edge, action, outcome, 0, "corr-1", subjectKey);

    private static PassiveMcpGovernor Governor(McpMode mode, IMcpAuditSink sink, IMcpBaselineStore store, params IMcpRule[] rules) =>
        new(Options.Create(new McpOptions { Mode = mode }), sink, new McpRuleEngine(rules), store);

    private static IMcpBaselineStore EmptyStore() => Substitute.For<IMcpBaselineStore>();

    [Fact]
    public async Task Off_nezaznamenava_a_povoluje()
    {
        var sink = Substitute.For<IMcpAuditSink>();
        var governor = Governor(McpMode.Off, sink, EmptyStore());

        governor.IsEnabled.Should().BeFalse();
        var decision = await governor.EvaluateAsync(Signal());

        decision.Allowed.Should().BeTrue();
        await sink.DidNotReceive().RecordAsync(Arg.Any<McpSignal>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Passive_zaznamena_a_nezasahuje()
    {
        var sink = Substitute.For<IMcpAuditSink>();
        var governor = Governor(McpMode.Passive, sink, EmptyStore());

        var decision = await governor.EvaluateAsync(Signal());

        decision.Allowed.Should().BeTrue("pasívne jadro nikdy neblokuje");
        await sink.Received(1).RecordAsync(Arg.Any<McpSignal>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Passive_F2_obohati_signal_o_riziko_z_pravidiel()
    {
        var sink = Substitute.For<IMcpAuditSink>();
        var governor = Governor(McpMode.Passive, sink, EmptyStore(), new SuspiciousPathRule());

        var decision = await governor.EvaluateAsync(Signal(action: "GET /../etc/passwd", outcome: "404"));

        decision.Allowed.Should().BeTrue();
        await sink.Received(1).RecordAsync(
            Arg.Is<McpSignal>(s => s.RiskScore >= 80 && s.Reason != null),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task F3_Evaluate_aktualizuje_baseline_subjektu()
    {
        var store = EmptyStore();
        var governor = Governor(McpMode.Passive, Substitute.For<IMcpAuditSink>(), store, new SuspiciousPathRule());

        await governor.EvaluateAsync(Signal(action: "GET /.env", outcome: "404", subjectKey: "subj-1"));

        store.Received(1).Observe("subj-1", Arg.Is<int>(r => r >= 80));
    }

    [Fact]
    public async Task F3_Screen_pod_prahom_povoli()
    {
        var store = EmptyStore();
        store.GetAccumulatedRisk("subj").Returns(100); // < 150
        var governor = Governor(McpMode.Passive, Substitute.For<IMcpAuditSink>(), store);

        var decision = await governor.ScreenAsync("subj");

        decision.Allowed.Should().BeTrue();
        decision.Action.Should().Be(McpAction.Allow);
    }

    [Fact]
    public async Task F3_Screen_nad_prahom_Passive_odporuca_ale_nevynucuje()
    {
        var store = EmptyStore();
        store.GetAccumulatedRisk("subj").Returns(200); // >= 150
        var sink = Substitute.For<IMcpAuditSink>();
        var governor = Governor(McpMode.Passive, sink, store);

        var decision = await governor.ScreenAsync("subj");

        decision.Action.Should().Be(McpAction.Throttle);
        decision.Allowed.Should().BeTrue("Passive je dry-run — odporúča, nevynucuje");
        await sink.Received(1).RecordAsync(Arg.Any<McpSignal>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task F3_Screen_nad_prahom_Active_throttle_neumozni()
    {
        var store = EmptyStore();
        store.GetAccumulatedRisk("subj").Returns(200);
        var governor = Governor(McpMode.Active, Substitute.For<IMcpAuditSink>(), store);

        var decision = await governor.ScreenAsync("subj");

        decision.Action.Should().Be(McpAction.Throttle);
        decision.Allowed.Should().BeFalse("Active aplikuje soft throttle");
    }
}
