using BenchmarkDotNet.Attributes;
using Kyberware.Core.Mcp;
using Kyberware.Core.Mcp.Rules;
using Microsoft.Extensions.Options;

namespace Kyberware.Benchmarks;

/// <summary>
/// Per-request réžia MCP rule engine (hot path edge seamu) — čistý vs škodlivý signál.
/// Cieľ: potvrdiť, že vyhodnotenie pravidiel je v rádoch nanosekúnd (zanedbateľné na request).
/// </summary>
[MemoryDiagnoser]
public class McpBenchmarks
{
    private McpRuleEngine _engine = null!;
    private McpSignal _clean = null!;
    private McpSignal _malicious = null!;

    [GlobalSetup]
    public void Setup()
    {
        var options = Options.Create(new McpOptions());
        _engine = new McpRuleEngine(
        [
            new SuspiciousPathRule(),
            new ServerErrorRule(),
            new AuthProbeRule(),
            new HoneypotRule(options),
            new CanaryRule(options),
        ]);

        _clean = new McpSignal(DateTimeOffset.UtcNow, McpSeam.Edge, "GET /api/v1/health", "200", 0, "corr");
        _malicious = new McpSignal(DateTimeOffset.UtcNow, McpSeam.Edge, "GET /../etc/passwd", "404", 0, "corr");
    }

    [Benchmark(Baseline = true)]
    public McpRuleVerdict RuleEngine_clean() => _engine.Evaluate(_clean);

    [Benchmark]
    public McpRuleVerdict RuleEngine_malicious() => _engine.Evaluate(_malicious);
}
