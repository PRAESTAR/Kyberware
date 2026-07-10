using FluentAssertions;
using Kyberware.Core.Mcp;
using Microsoft.Extensions.Options;

namespace Kyberware.UnitTests.Mcp;

/// <summary>F3 — in-memory baseline: akumulácia rizika v rolling okne + eviction po uplynutí okna.</summary>
public sealed class InMemoryMcpBaselineStoreTests
{
    private sealed class FixedClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = DateTimeOffset.UnixEpoch;

        public override DateTimeOffset GetUtcNow() => Now;
    }

    private static InMemoryMcpBaselineStore Store(FixedClock clock, int windowSeconds = 60) =>
        new(Options.Create(new McpOptions { BaselineWindowSeconds = windowSeconds }), clock);

    [Fact]
    public void Akumuluje_riziko_v_okne()
    {
        using var store = Store(new FixedClock());

        store.Observe("s", 80);
        store.Observe("s", 30);

        store.GetAccumulatedRisk("s").Should().Be(110);
    }

    [Fact]
    public void Neznamy_subjekt_je_nula()
    {
        using var store = Store(new FixedClock());

        store.GetAccumulatedRisk("neznamy").Should().Be(0);
    }

    [Fact]
    public void Stare_prispevky_vypadnu_z_okna()
    {
        var clock = new FixedClock();
        using var store = Store(clock, windowSeconds: 60);

        store.Observe("s", 80);
        clock.Now = clock.Now.AddSeconds(61); // mimo okna

        store.GetAccumulatedRisk("s").Should().Be(0, "starý príspevok vypadol z okna");

        store.Observe("s", 50); // nový príspevok v okne
        store.GetAccumulatedRisk("s").Should().Be(50);
    }

    [Fact]
    public void Sweep_uvolni_subjekty_ktore_sa_uz_nevratia()
    {
        var clock = new FixedClock();
        using var store = Store(clock, windowSeconds: 60);

        // Scan traffic: veľa unikátnych IP, každá spustí pravidlo raz a už sa nevráti.
        for (var i = 0; i < 100; i++)
        {
            store.Observe($"scanner-{i}", 80);
        }

        store.TrackedSubjects.Should().Be(100);

        clock.Now = clock.Now.AddSeconds(61); // okná expirovali
        store.Sweep();

        store.TrackedSubjects.Should().Be(0,
            "bez sweepu by kľúče expirovaných subjektov rástli do reštartu procesu (memory leak)");
    }

    [Fact]
    public void Sweep_nechá_aktivne_subjekty_nedotknute()
    {
        var clock = new FixedClock();
        using var store = Store(clock, windowSeconds: 60);

        store.Observe("aktivny", 80);
        store.Observe("stary", 40);
        clock.Now = clock.Now.AddSeconds(30);
        store.Observe("aktivny", 30); // čerstvý príspevok drží subjekt nažive

        clock.Now = clock.Now.AddSeconds(31); // "stary" je teraz 61 s starý, "aktivny" má 31 s príspevok
        store.Sweep();

        store.TrackedSubjects.Should().Be(1);
        store.GetAccumulatedRisk("aktivny").Should().Be(30, "expiroval len prvý príspevok");
        store.GetAccumulatedRisk("stary").Should().Be(0);
    }

    [Fact]
    public void Observe_po_sweepe_zalozi_subjekt_nanovo_bez_straty_prispevku()
    {
        var clock = new FixedClock();
        using var store = Store(clock, windowSeconds: 60);

        store.Observe("s", 80);
        clock.Now = clock.Now.AddSeconds(61);
        store.Sweep();
        store.TrackedSubjects.Should().Be(0);

        store.Observe("s", 50);

        store.TrackedSubjects.Should().Be(1);
        store.GetAccumulatedRisk("s").Should().Be(50, "príspevok po eviction sa nesmie stratiť");
    }
}
