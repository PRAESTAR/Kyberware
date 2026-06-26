using Microsoft.Extensions.Options;

namespace Kyberware.Core.Mcp;

/// <summary>
/// In-memory stav MCP (fáza F5) — počítadlá + ring buffer posledných signálov. Zároveň
/// <see cref="IMcpAuditSink"/> (aktualizuje sa pri každom zázname). **Bez PII** (neukladá subjekt/koreláciu).
/// </summary>
public sealed class InMemoryMcpStatus : IMcpAuditSink, IMcpStatus
{
    private const int Capacity = 50;

    private readonly object _gate = new();
    private readonly Queue<McpStatusEntry> _recent = new(Capacity);
    private readonly int _alertThreshold;
    private long _total;
    private long _alerts;

    public InMemoryMcpStatus(IOptions<McpOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        _alertThreshold = options.Value.AlertThreshold;
    }

    public ValueTask RecordAsync(McpSignal signal, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(signal);

        lock (_gate)
        {
            _total++;
            if (signal.RiskScore >= _alertThreshold)
            {
                _alerts++;
            }

            if (_recent.Count >= Capacity)
            {
                _recent.Dequeue();
            }

            _recent.Enqueue(new McpStatusEntry(signal.OccurredAtUtc, signal.Seam, signal.Action, signal.Outcome, signal.RiskScore));
        }

        return ValueTask.CompletedTask;
    }

    public McpStatusSnapshot GetSnapshot()
    {
        lock (_gate)
        {
            return new McpStatusSnapshot(_total, _alerts, _recent.Reverse().ToArray());
        }
    }
}
