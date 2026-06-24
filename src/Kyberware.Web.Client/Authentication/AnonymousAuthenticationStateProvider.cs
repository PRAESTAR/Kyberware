using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;

namespace Kyberware.Web.Client.Authentication;

/// <summary>
/// Fallback <see cref="AuthenticationStateProvider"/> ktorý vždy vráti
/// anonymný stav. Používa sa keď je SSO vypnuté
/// (Authentication:Enabled = false), aby <c>AuthorizeView</c> mohol
/// renderovať aj v anonymnom režime.
/// </summary>
public sealed class AnonymousAuthenticationStateProvider : AuthenticationStateProvider
{
    private static readonly Task<AuthenticationState> AnonymousState =
        Task.FromResult(new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity())));

    public override Task<AuthenticationState> GetAuthenticationStateAsync() => AnonymousState;
}
