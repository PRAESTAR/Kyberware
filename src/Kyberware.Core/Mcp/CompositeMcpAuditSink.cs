namespace Kyberware.Core.Mcp;

/// <summary>Rozvetví záznam signálu do viacerých <see cref="IMcpAuditSink"/> (napr. logger + status).</summary>
public sealed class CompositeMcpAuditSink : IMcpAuditSink
{
    private readonly IMcpAuditSink[] _sinks;

    public CompositeMcpAuditSink(IEnumerable<IMcpAuditSink> sinks)
    {
        ArgumentNullException.ThrowIfNull(sinks);
        _sinks = sinks.ToArray();
    }

    public async ValueTask RecordAsync(McpSignal signal, CancellationToken cancellationToken = default)
    {
        foreach (var sink in _sinks)
        {
            await sink.RecordAsync(signal, cancellationToken).ConfigureAwait(false);
        }
    }
}
