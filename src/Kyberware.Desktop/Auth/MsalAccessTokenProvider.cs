using Kyberware.Client.Auth;
using Kyberware.Client.Configuration;
using Microsoft.Identity.Client;

namespace Kyberware.Desktop.Auth;

/// <summary>
/// MSAL.NET public client + PKCE (ADR-0019 bod 2, rovnaký model ako mobil ADR-0016) —
/// žiadny client secret v appke. Poskytuje tichú aj interaktívnu autentifikáciu.
/// </summary>
public sealed class MsalAccessTokenProvider : IAccessTokenProvider
{
    private readonly IPublicClientApplication? _app;
    private readonly IReadOnlyList<string> _scopes;

    public MsalAccessTokenProvider(ClientOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        _scopes = options.Authentication.Scopes;

        // Bez vyplnenej konfigurácie (pred prvým spustením wizarda) ostáva appka odhlásená —
        // volania idú anonymne, funguje pre verejné endpointy (/api/v1/health).
        if (!options.IsConfigured)
        {
            _app = null;
            return;
        }

        _app = PublicClientApplicationBuilder
            .Create(options.Authentication.ClientId)
            .WithAuthority(options.Authentication.Authority)
            .WithRedirectUri("http://localhost")
            .Build();
    }

    public bool IsConfigured => _app is not null;

    public async Task<string?> GetAccessTokenAsync(CancellationToken cancellationToken)
    {
        if (_app is null)
        {
            return null;
        }

        var accounts = await _app.GetAccountsAsync().ConfigureAwait(false);
        var account = accounts.FirstOrDefault();
        if (account is null)
        {
            return null;
        }

        try
        {
            var result = await _app.AcquireTokenSilent(_scopes, account)
                .ExecuteAsync(cancellationToken)
                .ConfigureAwait(false);
            return result.AccessToken;
        }
        catch (MsalUiRequiredException)
        {
            return null;
        }
    }

    /// <summary>Interaktívne prihlásenie (systémový browser, Authorization Code + PKCE).</summary>
    public async Task<bool> SignInAsync(CancellationToken cancellationToken)
    {
        if (_app is null)
        {
            return false;
        }

        try
        {
            await _app.AcquireTokenInteractive(_scopes)
                .ExecuteAsync(cancellationToken)
                .ConfigureAwait(false);
            return true;
        }
        catch (MsalException)
        {
            return false;
        }
    }

    /// <summary>Odhlási všetky lokálne uložené účty (purge cache tokenov).</summary>
    public async Task SignOutAsync(CancellationToken cancellationToken)
    {
        if (_app is null)
        {
            return;
        }

        var accounts = await _app.GetAccountsAsync().ConfigureAwait(false);
        foreach (var account in accounts)
        {
            await _app.RemoveAsync(account).ConfigureAwait(false);
        }
    }
}
