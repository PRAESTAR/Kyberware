using FluentAssertions;
using Kyberware.Client.Api;
using Kyberware.Client.Offline;
using Kyberware.Shared.Configuration;
using NSubstitute;

namespace Kyberware.UnitTests.Client;

/// <summary>Cache-aside pre admin info — offline-read-only režim (ADR-0019 bod 5).</summary>
public sealed class OfflineAwareApplicationInfoProviderTests
{
    private static readonly ApplicationInfoDto SampleInfo = new(
        Application: "Kyberware",
        Environment: "Development",
        Version: "1.0.0",
        Commit: "abc1234",
        BuiltUtc: null,
        AuthenticationEnabled: false,
        ServerTimeUtc: DateTimeOffset.UtcNow,
        MinSupportedClientVersion: null);

    [Fact]
    public async Task Zive_data_sa_vratia_a_zaroven_ulozia_do_cache()
    {
        var apiClient = Substitute.For<IKyberwareApiClient>();
        apiClient.GetApplicationInfoAsync(Arg.Any<CancellationToken>()).Returns(SampleInfo);
        var cache = new InMemoryOfflineCache();
        var sut = new OfflineAwareApplicationInfoProvider(apiClient, cache);

        var result = await sut.GetAsync(CancellationToken.None);

        result.IsFromCache.Should().BeFalse();
        result.Value.Should().Be(SampleInfo);

        var cached = await cache.TryGetAsync<ApplicationInfoDto>("admin-info", CancellationToken.None);
        cached.Should().NotBeNull();
        cached!.Value.Should().Be(SampleInfo);
    }

    [Fact]
    public async Task Zlyhanie_spojenia_padne_na_cachovanu_hodnotu()
    {
        var apiClient = Substitute.For<IKyberwareApiClient>();
        apiClient.GetApplicationInfoAsync(Arg.Any<CancellationToken>())
            .Returns<Task<ApplicationInfoDto?>>(_ => throw new HttpRequestException("nedostupné"));
        var cache = new InMemoryOfflineCache();
        await cache.SetAsync("admin-info", SampleInfo, CancellationToken.None);
        var sut = new OfflineAwareApplicationInfoProvider(apiClient, cache);

        var result = await sut.GetAsync(CancellationToken.None);

        result.IsFromCache.Should().BeTrue();
        result.Value.Should().Be(SampleInfo);
        result.CachedAtUtc.Should().NotBeNull();
    }

    [Fact]
    public async Task Zlyhanie_spojenia_bez_cache_vrati_prazdny_vysledok()
    {
        var apiClient = Substitute.For<IKyberwareApiClient>();
        apiClient.GetApplicationInfoAsync(Arg.Any<CancellationToken>())
            .Returns<Task<ApplicationInfoDto?>>(_ => throw new HttpRequestException("nedostupné"));
        var cache = new InMemoryOfflineCache();
        var sut = new OfflineAwareApplicationInfoProvider(apiClient, cache);

        var result = await sut.GetAsync(CancellationToken.None);

        result.IsFromCache.Should().BeTrue();
        result.Value.Should().BeNull();
    }

    [Fact]
    public async Task Null_bez_vynimky_padne_tiez_na_cache()
    {
        var apiClient = Substitute.For<IKyberwareApiClient>();
        apiClient.GetApplicationInfoAsync(Arg.Any<CancellationToken>()).Returns((ApplicationInfoDto?)null);
        var cache = new InMemoryOfflineCache();
        await cache.SetAsync("admin-info", SampleInfo, CancellationToken.None);
        var sut = new OfflineAwareApplicationInfoProvider(apiClient, cache);

        var result = await sut.GetAsync(CancellationToken.None);

        result.IsFromCache.Should().BeTrue();
        result.Value.Should().Be(SampleInfo);
    }
}
