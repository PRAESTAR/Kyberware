using System.Collections.Concurrent;
using Microsoft.Extensions.Options;

namespace Kyberware.Core.Mcp;

/// <summary>
/// In-memory baseline (fáza F3) — per-subjekt rolling okno akumulovaného rizika. Thread-safe;
/// staré príspevky sa zahadzujú (TTL = <see cref="McpOptions"/> okno). Bez PII, krátka pamäť.
/// Distribuovaný store (napr. cez DB/Mongo) môže pribudnúť neskôr.
/// </summary>
/// <remarks>
/// <para>
/// Subjekt je hash klientskej IP — čítanie/zápis dokáže vyprázdniť jeho okno, ale **nikdy sa
/// nedozvie, že sa klient už nevráti**. Bez periodického upratovania by každá IP, ktorá raz
/// spustila pravidlo (scanner, 5xx, honeypot), držala záznam do reštartu procesu → neohraničený
/// rast pamäte pri internetovom scan trafficku (najmä IPv6). Preto je tu **sweeper**: časovač
/// odstráni subjekty, ktorých okno je celé expirované.
/// </para>
/// <para>
/// Sweep je sémanticky no-op — expirované príspevky aj tak prispievajú nulou. Zvyšná horná hranica
/// pamäte je „počet unikátnych rizikových IP za jeden sweep interval"; tvrdý strop zámerne nemáme
/// (zahadzovanie nových subjektov by útočníkovi umožnilo vypadnúť zo sledovania).
/// </para>
/// </remarks>
public sealed class InMemoryMcpBaselineStore : IMcpBaselineStore, IDisposable
{
    private static readonly TimeSpan MinSweepInterval = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan MaxSweepInterval = TimeSpan.FromMinutes(5);

    private readonly ConcurrentDictionary<string, Subject> _subjects = new(StringComparer.Ordinal);
    private readonly TimeProvider _timeProvider;
    private readonly TimeSpan _window;
    private readonly ITimer _sweepTimer;
    private int _sweeping;

    public InMemoryMcpBaselineStore(IOptions<McpOptions> options, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(options);
        _timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
        _window = TimeSpan.FromSeconds(Math.Max(1, options.Value.BaselineWindowSeconds));

        var interval = _window < MinSweepInterval ? MinSweepInterval
            : _window > MaxSweepInterval ? MaxSweepInterval
            : _window;

        _sweepTimer = _timeProvider.CreateTimer(
            static state => ((InMemoryMcpBaselineStore)state!).Sweep(), this, interval, interval);
    }

    /// <summary>Počet aktuálne sledovaných subjektov — diagnostika (rast = tlak scan trafficu).</summary>
    public int TrackedSubjects => _subjects.Count;

    public void Observe(string subjectKey, int riskScore)
    {
        ArgumentException.ThrowIfNullOrEmpty(subjectKey);
        if (riskScore <= 0)
        {
            return;
        }

        while (true)
        {
            var subject = _subjects.GetOrAdd(subjectKey, static _ => new Subject());
            lock (subject.Gate)
            {
                // Sweep medzitým subjekt vyradil (nastavil príznak aj odstránil kľúč — oboje pod
                // týmto zámkom), takže GetOrAdd v ďalšom kole vytvorí čerstvý. Bez tejto kontroly
                // by sme zapisovali do osirelej inštancie a príspevok by sa stratil.
                if (subject.Evicted)
                {
                    continue;
                }

                var now = _timeProvider.GetUtcNow();
                subject.Entries.Add((now, riskScore));
                Prune(subject, now);
                return;
            }
        }
    }

    public int GetAccumulatedRisk(string subjectKey)
    {
        ArgumentException.ThrowIfNullOrEmpty(subjectKey);

        // Dve kolá stačia: ak nám sweep vyradil subjekt medzi lookupom a zámkom, druhý lookup už
        // vidí buď nový subjekt (vytvorený súbežným Observe), alebo nič.
        for (var attempt = 0; attempt < 2; attempt++)
        {
            if (!_subjects.TryGetValue(subjectKey, out var subject))
            {
                return 0;
            }

            lock (subject.Gate)
            {
                if (subject.Evicted)
                {
                    continue;
                }

                Prune(subject, _timeProvider.GetUtcNow());
                var sum = 0;
                foreach (var (_, risk) in subject.Entries)
                {
                    sum += risk;
                }

                return sum;
            }
        }

        return 0;
    }

    /// <summary>
    /// Odstráni subjekty s celým expirovaným oknom. Volá periodicky časovač; testy ju volajú priamo
    /// (deterministicky, bez čakania na tik). Súbežné sweepy sa preskakujú.
    /// </summary>
    public void Sweep()
    {
        if (Interlocked.Exchange(ref _sweeping, 1) == 1)
        {
            return;
        }

        try
        {
            var now = _timeProvider.GetUtcNow();
            foreach (var pair in _subjects)
            {
                var subject = pair.Value;
                lock (subject.Gate)
                {
                    if (subject.Evicted)
                    {
                        continue;
                    }

                    Prune(subject, now);
                    if (subject.Entries.Count == 0)
                    {
                        // Príznak + odstránenie pod jedným zámkom; TryRemove(KeyValuePair) odstráni
                        // kľúč len ak tam stále visí táto inštancia (súbežný Observe ju už mohol
                        // nahradiť novou).
                        subject.Evicted = true;
                        _subjects.TryRemove(new KeyValuePair<string, Subject>(pair.Key, subject));
                    }
                }
            }
        }
        finally
        {
            Interlocked.Exchange(ref _sweeping, 0);
        }
    }

    public void Dispose() => _sweepTimer.Dispose();

    private void Prune(Subject subject, DateTimeOffset now)
    {
        var cutoff = now - _window;
        subject.Entries.RemoveAll(entry => entry.At < cutoff);
    }

    private sealed class Subject
    {
        public object Gate { get; } = new();

        public List<(DateTimeOffset At, int Risk)> Entries { get; } = [];

        /// <summary>Nastavené sweepom pod <see cref="Gate"/> tesne pred odstránením z mapy.</summary>
        public bool Evicted { get; set; }
    }
}
