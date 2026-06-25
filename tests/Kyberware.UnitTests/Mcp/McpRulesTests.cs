using FluentAssertions;
using Kyberware.Core.Mcp;
using Kyberware.Core.Mcp.Rules;

namespace Kyberware.UnitTests.Mcp;

/// <summary>Fáza F2 — known-bad pravidlá a agregácia v <see cref="McpRuleEngine"/>.</summary>
public sealed class McpRulesTests
{
    private static McpSignal Sig(string action = "GET /api/health", string outcome = "200") =>
        new(DateTimeOffset.UtcNow, McpSeam.Edge, action, outcome, 0, null);

    [Theory]
    [InlineData("GET /../etc/passwd")]
    [InlineData("GET /.env")]
    [InlineData("POST /api?q=union select *")]
    public void SuspiciousPath_oznaci_known_bad(string action)
    {
        new SuspiciousPathRule().Evaluate(Sig(action: action)).RiskScore.Should().Be(80);
    }

    [Fact]
    public void SuspiciousPath_cista_cesta_je_none()
    {
        new SuspiciousPathRule().Evaluate(Sig(action: "GET /api/admin/health")).Should().Be(McpRuleVerdict.None);
    }

    [Fact]
    public void ServerError_oznaci_5xx()
    {
        new ServerErrorRule().Evaluate(Sig(outcome: "500")).RiskScore.Should().Be(30);
        new ServerErrorRule().Evaluate(Sig(outcome: "200")).Should().Be(McpRuleVerdict.None);
    }

    [Fact]
    public void AuthProbe_oznaci_401_403()
    {
        new AuthProbeRule().Evaluate(Sig(outcome: "401")).RiskScore.Should().Be(20);
        new AuthProbeRule().Evaluate(Sig(outcome: "403")).RiskScore.Should().Be(20);
        new AuthProbeRule().Evaluate(Sig(outcome: "200")).Should().Be(McpRuleVerdict.None);
    }

    [Fact]
    public void Engine_agreguje_a_strop_100()
    {
        var engine = new McpRuleEngine([new SuspiciousPathRule(), new ServerErrorRule()]);

        var verdict = engine.Evaluate(Sig(action: "GET /../etc/passwd", outcome: "500"));

        verdict.RiskScore.Should().Be(100, "80 + 30 = 110, strop 100");
        verdict.Reason.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public void Engine_cisty_signal_je_none()
    {
        var engine = new McpRuleEngine([new SuspiciousPathRule(), new ServerErrorRule(), new AuthProbeRule()]);

        engine.Evaluate(Sig()).RiskScore.Should().Be(0);
    }
}
