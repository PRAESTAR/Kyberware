using FluentAssertions;
using Kyberware.Core.Mcp;
using Kyberware.Core.Mcp.Rules;
using Microsoft.Extensions.Options;
using NSubstitute;

namespace Kyberware.UnitTests.Mcp;

/// <summary>
/// Jadro MCP (F1–F4): pozoruje, skóruje (F2), vedie baseline (F3) a eskaluje cez behaviorálny
/// detektor (F4) na throttle/block. Passive nikdy nevynucuje; Active aplikuje reverzibilné akcie; Off = no-op.
/// </summary>
public sealed class PassiveMcpGovernorTests
{
    private static McpSignal Signal(string action = "GET /api/admin/health", string outcome = "200", string? subjectKey = null) =>
        new(DateTimeOffset.UtcNow, McpSeam.Edge, action, outcome, 0, "corr-1", subjectKey);

    private static PassiveMcpGovernor Governor(McpMode mode, IMcpAuditSink sink, IMcpBaselineStore store, params IMcpRule[] rules)
    {
        var options = Options.Create(new McpOptions { Mode = mode });
        return new PassiveMcpGovernor(options, sink, new McpRuleEngine(rules), store, new StatisticalBehavioralDetector(options), new InMemoryMcpControlState());
    }

    private static PassiveMcpGovernor Governor(McpOptions options, IMcpControlState controlState) =>
        new(Options.Create(options), Substitute.For<IMcpAuditSink>(), new McpRuleEngine([]),
            Substitute.For<IMcpBaselineStore>(), new StatisticalBehavioralDetector(Options.Create(options)), controlState);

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
    public async Task F3_Screen_soft_pasmo_Active_throttle()
    {
        var store = EmptyStore();
        store.GetAccumulatedRisk("subj").Returns(200); // 150..250 → throttle
        var sink = Substitute.For<IMcpAuditSink>();
        var governor = Governor(McpMode.Active, sink, store);

        var decision = await governor.ScreenAsync("subj");

        decision.Action.Should().Be(McpAction.Throttle);
        decision.Allowed.Should().BeFalse("Active aplikuje soft throttle");
        await sink.Received(1).RecordAsync(Arg.Any<McpSignal>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task F3_Screen_soft_pasmo_Passive_len_odporuca()
    {
        var store = EmptyStore();
        store.GetAccumulatedRisk("subj").Returns(200);
        var governor = Governor(McpMode.Passive, Substitute.For<IMcpAuditSink>(), store);

        var decision = await governor.ScreenAsync("subj");

        decision.Action.Should().Be(McpAction.Throttle);
        decision.Allowed.Should().BeTrue("Passive je dry-run — odporúča, nevynucuje");
    }

    [Fact]
    public async Task F4_Screen_kriticke_riziko_Active_blokne()
    {
        var store = EmptyStore();
        store.GetAccumulatedRisk("subj").Returns(300); // >= 250 → block
        var governor = Governor(McpMode.Active, Substitute.For<IMcpAuditSink>(), store);

        var decision = await governor.ScreenAsync("subj");

        decision.Action.Should().Be(McpAction.Block);
        decision.Allowed.Should().BeFalse("Active aplikuje hard block (403)");
    }

    [Fact]
    public async Task F4_Screen_kriticke_riziko_Passive_len_odporuca()
    {
        var store = EmptyStore();
        store.GetAccumulatedRisk("subj").Returns(300);
        var governor = Governor(McpMode.Passive, Substitute.For<IMcpAuditSink>(), store);

        var decision = await governor.ScreenAsync("subj");

        decision.Action.Should().Be(McpAction.Block);
        decision.Allowed.Should().BeTrue("Passive nikdy nevynucuje");
    }

    [Fact]
    public async Task ControlPlane_lockdown_blokuje_vsetko()
    {
        var governor = Governor(new McpOptions { Mode = McpMode.Passive }, new InMemoryMcpControlState { IsLockedDown = true });

        governor.IsLockedDown.Should().BeTrue();
        var decision = await governor.ScreenAsync("subj");

        decision.Allowed.Should().BeFalse("lockdown blokuje bez ohľadu na režim");
        decision.Action.Should().Be(McpAction.Block);
    }

    [Fact]
    public void ControlPlane_mode_override_prebije_config()
    {
        var governor = Governor(new McpOptions { Mode = McpMode.Off }, new InMemoryMcpControlState { ModeOverride = McpMode.Active });

        governor.Mode.Should().Be(McpMode.Active, "beh-time override prebije config Off");
        governor.IsEnabled.Should().BeTrue();
    }
}
