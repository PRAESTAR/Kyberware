using System.Collections.Concurrent;
using Microsoft.Extensions.Options;

namespace Kyberware.Core.Mcp;

/// <summary>
/// In-memory baseline (fáza F3) — per-subjekt rolling okno akumulovaného rizika. Thread-safe;
/// staré príspevky sa zahadzujú (TTL = <see cref="McpOptions"/> okno). Bez PII, krátka pamäť.
/// Distribuovaný store (napr. cez DB/Mongo) môže pribudnúť neskôr.
/// </summary>
public sealed class InMemoryMcpBaselineStore : IMcpBaselineStore
{
    private readonly ConcurrentDictionary<string, Subject> _subjects = new(StringComparer.Ordinal);
    private readonly TimeProvider _timeProvider;
    private readonly TimeSpan _window;

    public InMemoryMcpBaselineStore(IOptions<McpOptions> options, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(options);
        _timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
        _window = TimeSpan.FromSeconds(Math.Max(1, options.Value.BaselineWindowSeconds));
    }

    public void Observe(string subjectKey, int riskScore)
    {
        ArgumentException.ThrowIfNullOrEmpty(subjectKey);
        if (riskScore <= 0)
        {
            return;
        }

        var subject = _subjects.GetOrAdd(subjectKey, static _ => new Subject());
        var now = _timeProvider.GetUtcNow();
        lock (subject.Gate)
        {
            subject.Entries.Add((now, riskScore));
            Prune(subject, now);
        }
    }

    public int GetAccumulatedRisk(string subjectKey)
    {
        ArgumentException.ThrowIfNullOrEmpty(subjectKey);
        if (!_subjects.TryGetValue(subjectKey, out var subject))
        {
            return 0;
        }

        var now = _timeProvider.GetUtcNow();
        lock (subject.Gate)
        {
            Prune(subject, now);
            var sum = 0;
            foreach (var (_, risk) in subject.Entries)
            {
                sum += risk;
            }

            return sum;
        }
    }

    private void Prune(Subject subject, DateTimeOffset now)
    {
        var cutoff = now - _window;
        subject.Entries.RemoveAll(entry => entry.At < cutoff);
    }

    private sealed class Subject
    {
        public object Gate { get; } = new();

        public List<(DateTimeOffset At, int Risk)> Entries { get; } = [];
    }
}
