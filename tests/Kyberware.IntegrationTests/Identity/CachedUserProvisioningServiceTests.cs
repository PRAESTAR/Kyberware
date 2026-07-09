using FluentAssertions;
using Kyberware.Application.Abstractions;
using Kyberware.Infrastructure.Identity;
using Microsoft.Extensions.Caching.Memory;
using NSubstitute;

namespace Kyberware.IntegrationTests.Identity;

/// <summary>
/// Testy cache nad JIT provisioningom: pri JWT Bearer (ADR-0019) beží provisioning pri každom
/// requeste s tokenom — cache musí zabrániť SELECT + UPDATE na každé volanie (ADR-0008), ale
/// nesmie zamaskovať deaktiváciu konta ani zmenu e-mailu/mena v Entre (zdroj pravdy).
/// </summary>
public sealed class CachedUserProvisioningServiceTests
{
    private static readonly Guid Oid = Guid.NewGuid();

    private static (CachedUserProvisioningService Sut, IUserProvisioningService Inner) CreateSut(
        UserProvisioningResult innerResult)
    {
        var inner = Substitute.For<IUserProvisioningService>();
        inner.UpsertOnLoginAsync(Arg.Any<Guid>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(innerResult);
        var sut = new CachedUserProvisioningService(inner, new MemoryCache(new MemoryCacheOptions()));
        return (sut, inner);
    }

    [Fact]
    public async Task Druhe_volanie_v_okne_nejde_do_DB()
    {
        var (sut, inner) = CreateSut(new UserProvisioningResult(Guid.NewGuid(), IsActive: true, WasCreated: true));

        var first = await sut.UpsertOnLoginAsync(Oid, "jan@firma.sk", "Ján", CancellationToken.None);
        var second = await sut.UpsertOnLoginAsync(Oid, "jan@firma.sk", "Ján", CancellationToken.None);

        second.Should().Be(first, "cache vracia rovnaký výsledok bez DB round-tripu");
        await inner.Received(1).UpsertOnLoginAsync(Oid, "jan@firma.sk", "Ján", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Zmena_emailu_alebo_mena_z_Entra_obide_cache()
    {
        var (sut, inner) = CreateSut(new UserProvisioningResult(Guid.NewGuid(), IsActive: true, WasCreated: false));

        await sut.UpsertOnLoginAsync(Oid, "stare@firma.sk", "Staré Meno", CancellationToken.None);
        await sut.UpsertOnLoginAsync(Oid, "nove@firma.sk", "Staré Meno", CancellationToken.None);
        await sut.UpsertOnLoginAsync(Oid, "nove@firma.sk", "Nové Meno", CancellationToken.None);

        await inner.Received(3).UpsertOnLoginAsync(Oid, Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Neaktivny_vysledok_sa_necachuje_a_zahodi_aj_stary_aktivny_zapis()
    {
        var inner = Substitute.For<IUserProvisioningService>();
        var cache = new MemoryCache(new MemoryCacheOptions());
        var sut = new CachedUserProvisioningService(inner, cache);
        var userId = Guid.NewGuid();

        // 1. login: aktívny → cachuje sa.
        inner.UpsertOnLoginAsync(Oid, "jan@firma.sk", "Ján", Arg.Any<CancellationToken>())
            .Returns(new UserProvisioningResult(userId, IsActive: true, WasCreated: false));
        (await sut.UpsertOnLoginAsync(Oid, "jan@firma.sk", "Ján", CancellationToken.None)).IsActive.Should().BeTrue();

        // Admin medzitým konto deaktivoval — no cache stále drží aktívny výsledok. Simulujeme
        // vypršanie okna zmenou identity claimov (iný e-mail obíde cache) → inner vráti neaktívne.
        inner.UpsertOnLoginAsync(Oid, "jan2@firma.sk", "Ján", Arg.Any<CancellationToken>())
            .Returns(new UserProvisioningResult(userId, IsActive: false, WasCreated: false));
        (await sut.UpsertOnLoginAsync(Oid, "jan2@firma.sk", "Ján", CancellationToken.None)).IsActive.Should().BeFalse();

        // Neaktívny výsledok sa nesmie cachovať — ani sa nesmie vrátiť starý aktívny zápis:
        // ďalší pokus (aj s pôvodnými claimami) ide do DB, ktorá už konto eviduje ako neaktívne.
        inner.UpsertOnLoginAsync(Oid, "jan@firma.sk", "Ján", Arg.Any<CancellationToken>())
            .Returns(new UserProvisioningResult(userId, IsActive: false, WasCreated: false));
        (await sut.UpsertOnLoginAsync(Oid, "jan@firma.sk", "Ján", CancellationToken.None)).IsActive.Should().BeFalse(
            "po deaktivácii nesmie prežiť žiadny cachovaný aktívny výsledok");
        inner.ReceivedCalls().Should().HaveCount(3, "žiadne z volaní po deaktivácii nesmie obslúžiť cache");
    }
}
