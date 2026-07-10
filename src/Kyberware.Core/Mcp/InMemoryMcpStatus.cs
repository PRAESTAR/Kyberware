using Microsoft.Extensions.Options;

namespace Kyberware.Core.Mcp;

/// <summary>
/// In-memory stav MCP (fáza F5) — počítadlá + ring buffer posledných signálov. Zároveň
/// <see cref="IMcpAuditSink"/> (aktualizuje sa pri každom zázname). **Bez PII** (neukladá subjekt/koreláciu).
/// </summary>
/// <remarks>
/// <para>
/// Zapisuje sa na **každom** requeste (edge seam), takže zdieľaný zámok by bol serializačný bod
/// celej aplikácie — pri miliónoch requestov by všetky vlákna stáli v rade na jednom monitore.
/// Preto je zápis **lock-free**: počítadlá cez <see cref="Interlocked"/>, ring buffer ako pole
/// s atomickým posunom indexu (referenčný zápis prvku je atomický).
/// </para>
/// <para>
/// Dôsledok pre čítanie: snímka je *best-effort* — pri súbežnom zápise môže niektorý z posledných
/// slotov obsahovať práve prepisovanú položku. Pre diagnostický dashboard je to prijateľné a bolo
/// to tak aj predtým (snímka nikdy nebola konzistentný bod v čase voči bežiacim requestom).
/// </para>
/// </remarks>
public sealed class InMemoryMcpStatus : IMcpAuditSink, IMcpStatus
{
    private const int Capacity = 50;

    private readonly McpStatusEntry?[] _recent = new McpStatusEntry?[Capacity];
    private readonly int _alertThreshold;
    private long _total;
    private long _alerts;
    private long _writeIndex = -1;

    public InMemoryMcpStatus(IOptions<McpOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        _alertThreshold = options.Value.AlertThreshold;
    }

    public ValueTask RecordAsync(McpSignal signal, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(signal);

        Interlocked.Increment(ref _total);
        if (signal.RiskScore >= _alertThreshold)
        {
            Interlocked.Increment(ref _alerts);
        }

        var slot = (int)(Interlocked.Increment(ref _writeIndex) % Capacity);
        Volatile.Write(
            ref _recent[slot],
            new McpStatusEntry(signal.OccurredAtUtc, signal.Seam, signal.Action, signal.Outcome, signal.RiskScore));

        return ValueTask.CompletedTask;
    }

    public McpStatusSnapshot GetSnapshot()
    {
        var total = Interlocked.Read(ref _total);
        var alerts = Interlocked.Read(ref _alerts);
        var lastIndex = Interlocked.Read(ref _writeIndex);

        if (lastIndex < 0)
        {
            return new McpStatusSnapshot(total, alerts, []);
        }

        // Od najnovšieho po najstarší (rovnaké poradie ako pôvodné Queue.Reverse()).
        var count = (int)Math.Min(lastIndex + 1, Capacity);
        var recent = new List<McpStatusEntry>(count);
        for (var offset = 0; offset < count; offset++)
        {
            var slot = (int)((lastIndex - offset) % Capacity);
            var entry = Volatile.Read(ref _recent[slot]);
            if (entry is not null)
            {
                recent.Add(entry);
            }
        }

        return new McpStatusSnapshot(total, alerts, recent);
    }
}
