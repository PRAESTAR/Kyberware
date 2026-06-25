using FluentAssertions;
using Kyberware.Core.Mcp;
using Microsoft.Extensions.Options;

namespace Kyberware.UnitTests.Mcp;

/// <summary>F4 — behaviorálny detektor (eskalácia podľa rizika) + politika human-in-the-loop.</summary>
public sealed class McpBehavioralTests
{
    private static StatisticalBehavioralDetector Detector() =>
        new(Options.Create(new McpOptions { SoftActionThreshold = 150, BlockThreshold = 250 }));

    [Theory]
    [InlineData(0, McpAction.Allow)]
    [InlineData(149, McpAction.Allow)]
    [InlineData(150, McpAction.Throttle)]
    [InlineData(249, McpAction.Throttle)]
    [InlineData(250, McpAction.Block)]
    [InlineData(10000, McpAction.Block)]
    public void Detektor_eskaluje_podla_prahov(int accumulatedRisk, McpAction expected)
    {
        Detector().Evaluate(accumulatedRisk).Should().Be(expected);
    }

    [Fact]
    public void Detektor_nikdy_neeskaluje_na_lockdown()
    {
        // Invariant: automatická eskalácia sa zastaví na Block (reverzibilné).
        // Lockdown (nezvratné) je výhradne cez human-in-the-loop.
        Detector().Evaluate(int.MaxValue).Should().NotBe(McpAction.Lockdown);
    }

    [Fact]
    public void Lockdown_vyzaduje_human_approval_ostatne_nie()
    {
        McpActionPolicy.RequiresHumanApproval(McpAction.Lockdown).Should().BeTrue();
        McpActionPolicy.RequiresHumanApproval(McpAction.Block).Should().BeFalse();
        McpActionPolicy.RequiresHumanApproval(McpAction.Throttle).Should().BeFalse();
        McpActionPolicy.RequiresHumanApproval(McpAction.Allow).Should().BeFalse();
    }
}
