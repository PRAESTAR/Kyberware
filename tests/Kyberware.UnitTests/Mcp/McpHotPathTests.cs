using System.Security.Cryptography;
using System.Text;
using FluentAssertions;
using Kyberware.Core.Mcp;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Kyberware.UnitTests.Mcp;

/// <summary>
/// Invarianty hot pathu MCP (beží na každom requeste). Optimalizácie tu nesmú zmeniť správanie —
/// tieto testy fixujú to, čo sa zmeniť nesmie, a explicitne dokumentujú to, čo sa zmeniť smie.
/// </summary>
public sealed class McpHotPathTests
{
    private sealed class FixedClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = DateTimeOffset.UnixEpoch;

        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class CapturingLogger : ILogger<LoggerMcpAuditSink>
    {
        public List<LogLevel> Levels { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter) => Levels.Add(logLevel);
    }

    /// <summary>Referenčný (naivný) výpočet kľúča spred optimalizácie — zdroj pravdy pre zhodu.</summary>
    private static string Reference(string input) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(input)))[..16];

    [Theory]
    [InlineData("203.0.113.42")]
    [InlineData("2001:0db8:85a3:0000:0000:8a2e:0370:7334")]
    [InlineData("::1")]
    [InlineData("ľščťžýáíé")] // viacbajtové UTF-8 znaky
    public void SubjectKey_je_zhodny_s_naivnym_vypoctom(string input)
    {
        McpSubjectKey.From(input).Should().Be(Reference(input));
        McpSubjectKey.From(input.AsSpan()).Should().Be(Reference(input));
    }

    [Fact]
    public void SubjectKey_zvladne_vstup_dlhsi_nez_zasobnikovy_buffer()
    {
        // Nad 128 B UTF-8 sa siaha po poolovanom poli — výsledok musí byť rovnaký.
        var input = new string('x', 500);

        McpSubjectKey.From(input).Should().Be(Reference(input)).And.HaveLength(16);
    }

    [Fact]
    public void SubjectKey_prazdny_vstup_je_null()
    {
        McpSubjectKey.From(null).Should().BeNull();
        McpSubjectKey.From(string.Empty).Should().BeNull();
    }

    [Fact]
    public void Baseline_agreguje_prispevky_v_ramci_sekundy()
    {
        var clock = new FixedClock();
        using var store = new InMemoryMcpBaselineStore(
            Options.Create(new McpOptions { BaselineWindowSeconds = 60 }), clock);

        // Tisíce príspevkov v jednej sekunde (scan flood) sa zlejú do jedného bucketu — pamäť
        // subjektu je ohraničená oknom, nie rýchlosťou útoku. Súčet ostáva presný.
        for (var i = 0; i < 1_000; i++)
        {
            clock.Now = DateTimeOffset.UnixEpoch.AddMilliseconds(i % 1_000);
            store.Observe("flood", 10);
        }

        store.GetAccumulatedRisk("flood").Should().Be(10_000);
        store.TrackedSubjects.Should().Be(1);
    }

    [Fact]
    public void Baseline_drzi_riziko_do_konca_sekundoveho_bucketu()
    {
        var clock = new FixedClock();
        using var store = new InMemoryMcpBaselineStore(
            Options.Create(new McpOptions { BaselineWindowSeconds = 60 }), clock);

        clock.Now = DateTimeOffset.UnixEpoch.AddMilliseconds(200);
        store.Observe("s", 80);

        // Bucket [0 s, 1 s) vypadne z okna, až keď jeho **koniec** spadne pod cutoff. Riziko sa teda
        // drží nanajvýš o sekundu dlhšie než pri príspevkoch s presnosťou na tik — konzervatívny
        // smer (nikdy nie kratšie), cena za ohraničenú pamäť.
        clock.Now = DateTimeOffset.UnixEpoch.AddSeconds(60).AddMilliseconds(500);
        store.GetAccumulatedRisk("s").Should().Be(80);

        clock.Now = DateTimeOffset.UnixEpoch.AddSeconds(61);
        store.GetAccumulatedRisk("s").Should().Be(0);
    }

    [Fact]
    public async Task Status_vracia_najnovsie_signaly_ako_prve()
    {
        var status = new InMemoryMcpStatus(Options.Create(new McpOptions { AlertThreshold = 70 }));

        for (var i = 0; i < 60; i++) // viac než kapacita ring bufferu (50)
        {
            await status.RecordAsync(new McpSignal(DateTimeOffset.UtcNow, McpSeam.Edge, $"a{i}", "200", 0, null));
        }

        var snapshot = status.GetSnapshot();

        snapshot.Total.Should().Be(60);
        snapshot.Recent.Should().HaveCount(50, "ring buffer drží posledných 50");
        snapshot.Recent[0].Action.Should().Be("a59", "najnovší je prvý");
        snapshot.Recent[^1].Action.Should().Be("a10", "najstarší ešte v okne");
    }

    [Fact]
    public async Task Status_zvlada_subezne_zapisy_bez_straty_pocitadla()
    {
        var status = new InMemoryMcpStatus(Options.Create(new McpOptions { AlertThreshold = 70 }));
        var signal = new McpSignal(DateTimeOffset.UtcNow, McpSeam.Edge, "a", "200", 90, null);

        await Parallel.ForAsync(0, 1_000, async (_, ct) => await status.RecordAsync(signal, ct));

        var snapshot = status.GetSnapshot();

        snapshot.Total.Should().Be(1_000, "počítadlá sú lock-free, nie stratové");
        snapshot.Alerts.Should().Be(1_000);
    }

    [Theory]
    [InlineData(0, LogLevel.Debug)]      // bežný request — duplikoval by request log hostiteľa
    [InlineData(30, LogLevel.Information)] // pravidlo zabralo, ale nie je to alert
    [InlineData(90, LogLevel.Warning)]   // alert (>= AlertThreshold)
    public async Task AuditSink_loguje_podla_zavaznosti(int riskScore, LogLevel expected)
    {
        var logger = new CapturingLogger();
        var sink = new LoggerMcpAuditSink(logger, Options.Create(new McpOptions { AlertThreshold = 70 }));

        await sink.RecordAsync(new McpSignal(DateTimeOffset.UtcNow, McpSeam.Edge, "GET /x", "200", riskScore, null));

        logger.Levels.Should().ContainSingle().Which.Should().Be(expected);
    }
}
