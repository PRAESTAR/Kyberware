using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Kyberware.Client.Api;
using Kyberware.Shared.Configuration;

namespace Kyberware.UnitTests.Client;

/// <summary>Typovaný HTTP klient voči Kyberware.Api — jediný vstupný bod natívneho klienta (ADR-0019).</summary>
public sealed class KyberwareApiClientTests
{
    [Fact]
    public async Task CheckHealthAsync_vrati_true_pri_200()
    {
        using var httpClient = CreateHttpClient(new StubHttpMessageHandler(HttpStatusCode.OK));
        var sut = new KyberwareApiClient(httpClient);

        var healthy = await sut.CheckHealthAsync(CancellationToken.None);

        healthy.Should().BeTrue();
    }

    [Fact]
    public async Task CheckHealthAsync_vrati_false_pri_chybe()
    {
        using var httpClient = CreateHttpClient(new StubHttpMessageHandler(HttpStatusCode.ServiceUnavailable));
        var sut = new KyberwareApiClient(httpClient);

        var healthy = await sut.CheckHealthAsync(CancellationToken.None);

        healthy.Should().BeFalse();
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.NotFound)]
    public async Task GetApplicationInfoAsync_vrati_null_ked_diagnostika_nie_je_dostupna(HttpStatusCode statusCode)
    {
        using var httpClient = CreateHttpClient(new StubHttpMessageHandler(statusCode));
        var sut = new KyberwareApiClient(httpClient);

        var info = await sut.GetApplicationInfoAsync(CancellationToken.None);

        info.Should().BeNull();
    }

    [Fact]
    public async Task GetApplicationInfoAsync_parsuje_dto_pri_200()
    {
        var dto = new ApplicationInfoDto(
            Application: "Kyberware",
            Environment: "Development",
            Version: "1.0.0",
            Commit: "abc1234",
            BuiltUtc: null,
            AuthenticationEnabled: false,
            ServerTimeUtc: DateTimeOffset.UtcNow,
            MinSupportedClientVersion: null);

        using var content = JsonContent.Create(dto);
        using var httpClient = CreateHttpClient(new StubHttpMessageHandler(HttpStatusCode.OK, content));
        var sut = new KyberwareApiClient(httpClient);

        var info = await sut.GetApplicationInfoAsync(CancellationToken.None);

        info.Should().NotBeNull();
        info!.Application.Should().Be("Kyberware");
        info.Version.Should().Be("1.0.0");
    }

    private static HttpClient CreateHttpClient(HttpMessageHandler handler) =>
        new(handler) { BaseAddress = new Uri("https://api.example.local") };
}
