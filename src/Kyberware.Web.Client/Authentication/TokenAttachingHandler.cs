using Microsoft.AspNetCore.Components.WebAssembly.Authentication;

namespace Kyberware.Web.Client.Authentication;

/// <summary>
/// HTTP handler ktorý automaticky pridá Bearer access token z MSAL na každý odchádzajúci request.
/// Aktivuje sa iba keď je MSAL zaregistrované (Authentication:Enabled = true).
/// </summary>
public sealed class TokenAttachingHandler : DelegatingHandler
{
    private readonly IAccessTokenProvider _tokenProvider;
    private readonly IReadOnlyList<string> _scopes;

    public TokenAttachingHandler(IAccessTokenProvider tokenProvider, IReadOnlyList<string> scopes)
    {
        _tokenProvider = tokenProvider;
        _scopes = scopes;
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var tokenResult = await _tokenProvider.RequestAccessToken(new AccessTokenRequestOptions
        {
            Scopes = _scopes,
        });

        if (tokenResult.TryGetToken(out var token))
        {
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token.Value);
        }

        return await base.SendAsync(request, cancellationToken);
    }
}
