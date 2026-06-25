using FluentAssertions;
using Kyberware.Core.Mcp;
using Kyberware.Core.Mcp.Rules;
using Microsoft.Extensions.Options;
using NSubstitute;

namespace Kyberware.UnitTests.Mcp;

/// <summary>
/// Pasívne jadro (F1–F2): <see cref="McpMode.Off"/> = no-op, <see cref="McpMode.Passive"/> zaznamená
/// a **nikdy neblokuje** (vždy Allow); v F2 navyše obohatí signál o riziko z pravidiel.
/// </summary>
public sealed class PassiveMcpGovernorTests
{
    private static McpSignal Signal(string action = "GET /api/admin/health", string outcome = "200") =>
        new(DateTimeOffset.UtcNow, McpSeam.Edge, action, outcome, 0, "corr-1");

    private static PassiveMcpGovernor Governor(McpMode mode, IMcpAuditSink sink, params IMcpRule[] rules) =>
        new(Options.Create(new McpOptions { Mode = mode }), sink, new McpRuleEngine(rules));

    [Fact]
    public async Task Off_nezaznamenava_a_povoluje()
    {
        var sink = Substitute.For<IMcpAuditSink>();
        var governor = Governor(McpMode.Off, sink);

        governor.IsEnabled.Should().BeFalse();
        var decision = await governor.EvaluateAsync(Signal());

        decision.Allowed.Should().BeTrue();
        await sink.DidNotReceive().RecordAsync(Arg.Any<McpSignal>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Passive_zaznamena_a_nezasahuje()
    {
        var sink = Substitute.For<IMcpAuditSink>();
        var governor = Governor(McpMode.Passive, sink);

        governor.IsEnabled.Should().BeTrue();
        var decision = await governor.EvaluateAsync(Signal());

        decision.Allowed.Should().BeTrue("pasívne jadro nikdy neblokuje");
        await sink.Received(1).RecordAsync(Arg.Any<McpSignal>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Passive_F2_obohati_signal_o_riziko_z_pravidiel()
    {
        var sink = Substitute.For<IMcpAuditSink>();
        var governor = Governor(McpMode.Passive, sink, new SuspiciousPathRule());

        var decision = await governor.EvaluateAsync(Signal(action: "GET /../etc/passwd", outcome: "404"));

        decision.Allowed.Should().BeTrue("F2 stále neblokuje (enforce je F4)");
        await sink.Received(1).RecordAsync(
            Arg.Is<McpSignal>(s => s.RiskScore >= 80 && s.Reason != null),
            Arg.Any<CancellationToken>());
    }
}
