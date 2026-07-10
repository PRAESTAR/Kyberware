using BenchmarkDotNet.Attributes;
using Kyberware.Core.Mcp;
using Microsoft.Extensions.Options;

namespace Kyberware.Benchmarks;

/// <summary>
/// Hot path MCP edge seamu — komponenty, ktoré bežia na **každom** requeste, keď je MCP zapnuté
/// (default seed je <c>Passive</c>). Merajú sa alokácie aj kontencia: pri miliónoch requestov je
/// každá alokácia na request GC tlak a každý zdieľaný zámok serializačný bod.
/// </summary>
[MemoryDiagnoser]
[ShortRunJob]
public class McpHotPathBenchmarks
{
    private const int ContendedThreads = 64;

    private InMemoryMcpStatus _status = null!;
    private InMemoryMcpBaselineStore _baseline = null!;
    private McpSignal _signal = null!;

    [GlobalSetup]
    public void Setup()
    {
        var options = Options.Create(new McpOptions());
        _status = new InMemoryMcpStatus(options);
        _baseline = new InMemoryMcpBaselineStore(options, TimeProvider.System);
        _signal = new McpSignal(DateTimeOffset.UtcNow, McpSeam.Edge, "GET /api/v1/health", "200", 0, "corr", "subject");

        _baseline.Observe("subject", 10);
    }

    [GlobalCleanup]
    public void Cleanup() => _baseline.Dispose();

    /// <summary>Pseudonymizácia subjektu z IP — raz na request pri zapnutom MCP.</summary>
    [Benchmark]
    public string? SubjectKey_from_ip() => McpSubjectKey.From("203.0.113.42");

    /// <summary>Zápis do audit status sinku — raz na request (počítadlá + ring buffer).</summary>
    [Benchmark]
    public ValueTask Status_record() => _status.RecordAsync(_signal);

    /// <summary>To isté pod súbežnosťou — odhalí zdieľaný zámok ako serializačný bod.</summary>
    [Benchmark]
    public void Status_record_contended() =>
        Parallel.For(0, ContendedThreads, _ => _status.RecordAsync(_signal));

    /// <summary>Čítanie akumulovaného rizika — raz na request v ScreenAsync.</summary>
    [Benchmark]
    public int Baseline_read() => _baseline.GetAccumulatedRisk("subject");

    /// <summary>Zápis rizikového príspevku do rolling okna.</summary>
    [Benchmark]
    public void Baseline_observe() => _baseline.Observe("subject", 10);
}
