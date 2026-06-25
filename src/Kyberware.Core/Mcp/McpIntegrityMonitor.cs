using System.Reflection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Kyberware.Core.Mcp;

/// <summary>
/// Integrity self-check (fáza F5) — pri štarte zaznamená SHA-256 kritických súborov a periodicky
/// overuje, či sa nezmenili. Zmena → **maximálne riziko** alert (možná manipulácia binárok/configu).
/// Opt-in (<see cref="McpOptions.IntegrityEnabled"/>); pure-managed (funguje aj na Server 2019).
/// </summary>
public sealed class McpIntegrityMonitor : BackgroundService
{
    private readonly IMcpAuditSink _auditSink;
    private readonly TimeSpan _interval;
    private readonly string[] _paths;

    public McpIntegrityMonitor(IOptions<McpOptions> options, IMcpAuditSink auditSink)
    {
        ArgumentNullException.ThrowIfNull(options);
        _auditSink = auditSink ?? throw new ArgumentNullException(nameof(auditSink));
        _interval = TimeSpan.FromSeconds(Math.Max(5, options.Value.IntegrityIntervalSeconds));
        _paths = ResolvePaths(options.Value.IntegrityPaths);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var baseline = Snapshot();
        using var timer = new PeriodicTimer(_interval);

        while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false))
        {
            var current = Snapshot();
            foreach (var (path, hash) in current)
            {
                if (baseline.TryGetValue(path, out var original) && !string.Equals(original, hash, StringComparison.Ordinal))
                {
                    await _auditSink.RecordAsync(
                        new McpSignal(
                            DateTimeOffset.UtcNow,
                            McpSeam.System,
                            $"INTEGRITY {Path.GetFileName(path)}",
                            "changed",
                            100,
                            CorrelationId: null,
                            SubjectKey: null,
                            Reason: "Zmena kritického súboru — možná manipulácia"),
                        stoppingToken).ConfigureAwait(false);
                }
            }

            baseline = current; // re-baseline, aby sme nehlásili opakovane tú istú zmenu
        }
    }

    private Dictionary<string, string> Snapshot()
    {
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var path in _paths)
        {
            var hash = McpFileHash.Compute(path);
            if (hash is not null)
            {
                map[path] = hash;
            }
        }

        return map;
    }

    private static string[] ResolvePaths(string[] configured)
    {
        if (configured.Length > 0)
        {
            return configured;
        }

        var baseDir = AppContext.BaseDirectory;
        return
        [
            Path.Combine(baseDir, "kyberware.json"),
            Assembly.GetEntryAssembly()?.Location ?? string.Empty,
        ];
    }
}
