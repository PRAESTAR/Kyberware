using FluentAssertions;
using Kyberware.Core.Mcp;
using Kyberware.Core.Mcp.Rules;
using Microsoft.Extensions.Options;

namespace Kyberware.UnitTests.Mcp;

/// <summary>F5 — honeypoty, canary tokeny, status (dashboard) a integrity hash.</summary>
public sealed class McpF5Tests
{
    private static McpSignal Sig(string action) =>
        new(DateTimeOffset.UtcNow, McpSeam.Edge, action, "404", 0, null);

    [Fact]
    public void Honeypot_zasah_je_max_riziko()
    {
        var rule = new HoneypotRule(Options.Create(new McpOptions { Honeypots = ["/.git/config"] }));

        rule.Evaluate(Sig("GET /.git/config")).RiskScore.Should().Be(100);
        rule.Evaluate(Sig("GET /api/health")).Should().Be(McpRuleVerdict.None);
    }

    [Fact]
    public void Canary_token_je_max_riziko()
    {
        var rule = new CanaryRule(Options.Create(new McpOptions { CanaryTokens = ["CANARY-123"] }));

        rule.Evaluate(Sig("GET /api?key=CANARY-123")).RiskScore.Should().Be(100);
        rule.Evaluate(Sig("GET /api?key=real")).Should().Be(McpRuleVerdict.None);
    }

    [Fact]
    public async Task Status_pocita_signaly_a_alerty()
    {
        var status = new InMemoryMcpStatus(Options.Create(new McpOptions { AlertThreshold = 70 }));

        await status.RecordAsync(new McpSignal(DateTimeOffset.UtcNow, McpSeam.Edge, "a", "200", 10, null));
        await status.RecordAsync(new McpSignal(DateTimeOffset.UtcNow, McpSeam.Edge, "b", "403", 90, null));

        var snapshot = status.GetSnapshot();
        snapshot.Total.Should().Be(2);
        snapshot.Alerts.Should().Be(1, "len jeden signál prekročil AlertThreshold");
        snapshot.Recent.Should().HaveCount(2);
        snapshot.Recent[0].Action.Should().Be("b", "najnovší signál je prvý");
    }

    [Fact]
    public void FileHash_detekuje_zmenu_a_chybajuci_subor()
    {
        var path = Path.Combine(Path.GetTempPath(), $"mcp-int-{Guid.NewGuid():N}.tmp");
        try
        {
            File.WriteAllText(path, "obsah-1");
            var hash1 = McpFileHash.Compute(path);

            File.WriteAllText(path, "obsah-2");
            var hash2 = McpFileHash.Compute(path);

            hash1.Should().NotBeNullOrEmpty();
            hash2.Should().NotBe(hash1, "zmena obsahu → iný hash");
        }
        finally
        {
            File.Delete(path);
        }

        McpFileHash.Compute(Path.Combine(Path.GetTempPath(), $"neexistuje-{Guid.NewGuid():N}")).Should().BeNull();
    }
}
