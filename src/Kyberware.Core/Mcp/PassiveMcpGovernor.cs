using Microsoft.Extensions.Options;

namespace Kyberware.Core.Mcp;

/// <summary>
/// Fáza F1 — **pasívne** jadro: pozoruje a zaznamenáva signály, ale **nikdy nezasahuje**
/// (vždy <see cref="McpDecision.Allow"/>). Pri <see cref="McpMode.Off"/> je no-op.
/// Vynucovanie (Active block/lockdown) príde vo fáze F4 — vtedy túto implementáciu vystrieda
/// (alebo rozšíri) aktívny governor.
/// </summary>
public sealed class PassiveMcpGovernor : IMcpGovernor
{
    private readonly IMcpAuditSink _auditSink;

    public PassiveMcpGovernor(IOptions<McpOptions> options, IMcpAuditSink auditSink)
    {
        ArgumentNullException.ThrowIfNull(options);
        _auditSink = auditSink ?? throw new ArgumentNullException(nameof(auditSink));
        Mode = options.Value.Mode;
    }

    public McpMode Mode { get; }

    public bool IsEnabled => Mode != McpMode.Off;

    public async ValueTask<McpDecision> EvaluateAsync(McpSignal signal, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(signal);

        if (!IsEnabled)
        {
            return McpDecision.Allow;
        }

        await _auditSink.RecordAsync(signal, cancellationToken).ConfigureAwait(false);

        // F1: pozoruje, nezasahuje. Aj v Active (zatiaľ) len pozoruje — enforce je F4.
        return McpDecision.Allow;
    }
}
