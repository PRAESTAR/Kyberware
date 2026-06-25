using FluentAssertions;
using Kyberware.Core.Mcp;
using Microsoft.Extensions.Options;
using NSubstitute;

namespace Kyberware.UnitTests.Mcp;

/// <summary>
/// Fáza F1 — pasívne jadro: <see cref="McpMode.Off"/> = no-op (nezaznamenáva), <see cref="McpMode.Passive"/>
/// = zaznamená a **nikdy neblokuje** (vždy Allow).
/// </summary>
public sealed class PassiveMcpGovernorTests
{
    private static McpSignal Signal() =>
        new(DateTimeOffset.UtcNow, McpSeam.Edge, "GET /api/admin/health", "200", 0, "corr-1");

    private static PassiveMcpGovernor Governor(McpMode mode, IMcpAuditSink sink) =>
        new(Options.Create(new McpOptions { Mode = mode }), sink);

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

        decision.Allowed.Should().BeTrue("F1 pasívne jadro nikdy neblokuje");
        await sink.Received(1).RecordAsync(Arg.Any<McpSignal>(), Arg.Any<CancellationToken>());
    }
}
