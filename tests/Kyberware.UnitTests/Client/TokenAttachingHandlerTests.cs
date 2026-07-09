using FluentAssertions;
using Kyberware.Client.Auth;
using Kyberware.Client.Http;
using NSubstitute;

namespace Kyberware.UnitTests.Client;

/// <summary>Bearer token attachment — funguje aj anonymne (žiadny prihlásený účet), ADR-0019 bod 2.</summary>
public sealed class TokenAttachingHandlerTests
{
    [Fact]
    public async Task Prihlaseny_pouzivatel_dostane_authorization_hlavicku()
    {
        var tokenProvider = Substitute.For<IAccessTokenProvider>();
        tokenProvider.GetAccessTokenAsync(Arg.Any<CancellationToken>()).Returns("access-token-123");

        var inner = new StubHttpMessageHandler();
        using var handler = new TokenAttachingHandler(tokenProvider) { InnerHandler = inner };
        using var invoker = new HttpMessageInvoker(handler);

        using var request = new HttpRequestMessage(HttpMethod.Get, "https://api.example.local/api/v1/admin/info");
        await invoker.SendAsync(request, CancellationToken.None);

        inner.CapturedRequest!.Headers.Authorization.Should().NotBeNull();
        inner.CapturedRequest.Headers.Authorization!.Scheme.Should().Be("Bearer");
        inner.CapturedRequest.Headers.Authorization.Parameter.Should().Be("access-token-123");
    }

    [Fact]
    public async Task Bez_prihlasenia_request_prejde_anonymne()
    {
        var tokenProvider = Substitute.For<IAccessTokenProvider>();
        tokenProvider.GetAccessTokenAsync(Arg.Any<CancellationToken>()).Returns((string?)null);

        var inner = new StubHttpMessageHandler();
        using var handler = new TokenAttachingHandler(tokenProvider) { InnerHandler = inner };
        using var invoker = new HttpMessageInvoker(handler);

        using var request = new HttpRequestMessage(HttpMethod.Get, "https://api.example.local/api/v1/health");
        await invoker.SendAsync(request, CancellationToken.None);

        inner.CapturedRequest!.Headers.Authorization.Should().BeNull();
    }
}
