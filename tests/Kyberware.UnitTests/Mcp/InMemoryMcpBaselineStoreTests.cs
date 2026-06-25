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
        var store = Store(new FixedClock());

        store.Observe("s", 80);
        store.Observe("s", 30);

        store.GetAccumulatedRisk("s").Should().Be(110);
    }

    [Fact]
    public void Neznamy_subjekt_je_nula()
    {
        Store(new FixedClock()).GetAccumulatedRisk("neznamy").Should().Be(0);
    }

    [Fact]
    public void Stare_prispevky_vypadnu_z_okna()
    {
        var clock = new FixedClock();
        var store = Store(clock, windowSeconds: 60);

        store.Observe("s", 80);
        clock.Now = clock.Now.AddSeconds(61); // mimo okna

        store.GetAccumulatedRisk("s").Should().Be(0, "starý príspevok vypadol z okna");

        store.Observe("s", 50); // nový príspevok v okne
        store.GetAccumulatedRisk("s").Should().Be(50);
    }
}
