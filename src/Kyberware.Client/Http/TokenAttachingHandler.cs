using System.Net.Http.Headers;
using Kyberware.Client.Auth;

namespace Kyberware.Client.Http;

/// <summary>
/// Pripája <c>Authorization: Bearer</c> hlavičku, ak je používateľ prihlásený. Bez prihlásenia
/// request pokračuje anonymne — funguje aj pre verejné endpointy (napr. <c>/api/v1/health</c>).
/// </summary>
public sealed class TokenAttachingHandler : DelegatingHandler
{
    private readonly IAccessTokenProvider _tokenProvider;

    public TokenAttachingHandler(IAccessTokenProvider tokenProvider)
    {
        ArgumentNullException.ThrowIfNull(tokenProvider);
        _tokenProvider = tokenProvider;
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var token = await _tokenProvider.GetAccessTokenAsync(cancellationToken).ConfigureAwait(false);
        if (!string.IsNullOrWhiteSpace(token))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
    }
}
