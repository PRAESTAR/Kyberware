using FluentAssertions;
using Kyberware.Client.Http;

namespace Kyberware.UnitTests.Client;

/// <summary>X-Client-Version hlavička pre kompatibilitu s Client:MinSupportedVersion (ADR-0019 bod 4).</summary>
public sealed class ClientVersionHandlerTests
{
    [Fact]
    public async Task Pripaja_hlavicku_s_verziou_klienta()
    {
        var inner = new StubHttpMessageHandler();
        using var handler = new ClientVersionHandler("1.2.3") { InnerHandler = inner };
        using var invoker = new HttpMessageInvoker(handler);

        using var request = new HttpRequestMessage(HttpMethod.Get, "https://api.example.local/api/v1/health");
        await invoker.SendAsync(request, CancellationToken.None);

        inner.CapturedRequest.Should().NotBeNull();
        inner.CapturedRequest!.Headers.GetValues("X-Client-Version").Should().ContainSingle("1.2.3");
    }

    [Fact]
    public async Task Neprepisuje_uz_existujucu_hlavicku()
    {
        var inner = new StubHttpMessageHandler();
        using var handler = new ClientVersionHandler("1.2.3") { InnerHandler = inner };
        using var invoker = new HttpMessageInvoker(handler);

        using var request = new HttpRequestMessage(HttpMethod.Get, "https://api.example.local/api/v1/health");
        request.Headers.Add("X-Client-Version", "9.9.9");
        await invoker.SendAsync(request, CancellationToken.None);

        inner.CapturedRequest!.Headers.GetValues("X-Client-Version").Should().ContainSingle("9.9.9");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Prazdna_verzia_zlyha_pri_konstrukcii(string? version)
    {
        var act = () => new ClientVersionHandler(version!);

        act.Should().Throw<ArgumentException>();
    }
}
