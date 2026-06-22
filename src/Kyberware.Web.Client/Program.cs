using Kyberware.Web.Client;
using Kyberware.Web.Client.Authentication;
using Kyberware.Web.Client.Services;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Authentication;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// Microsoft Entra (MSAL) — registruje sa iba ak Authentication:Enabled = true.
var authSection = builder.Configuration.GetSection(AuthenticationOptions.SectionName);
var authOptions = authSection.Get<AuthenticationOptions>() ?? new AuthenticationOptions();

if (authOptions.Enabled)
{
    builder.Services.AddMsalAuthentication(options =>
    {
        var entra = authOptions.MicrosoftEntra;
        options.ProviderOptions.Authentication.Authority = entra.Authority;
        options.ProviderOptions.Authentication.ClientId = entra.ClientId;
        options.ProviderOptions.Authentication.RedirectUri =
            new Uri(new Uri(builder.HostEnvironment.BaseAddress), entra.RedirectUri).ToString();
        options.ProviderOptions.Authentication.PostLogoutRedirectUri =
            new Uri(new Uri(builder.HostEnvironment.BaseAddress), entra.PostLogoutRedirectUri).ToString();

        foreach (var scope in entra.Scopes)
        {
            options.ProviderOptions.DefaultAccessTokenScopes.Add(scope);
        }
    });
}
else
{
    // Anonymný fallback aby AuthorizeView fungoval aj pri vypnutom SSO.
    builder.Services.AddAuthorizationCore();
    builder.Services.AddScoped<AuthenticationStateProvider, AnonymousAuthenticationStateProvider>();
}

// HTTP klient na host (Kyberware.Web) — admin endpointy.
// Pri zapnutej autentifikácii sa Bearer token automaticky pripojí.
builder.Services.AddScoped(sp =>
{
    var baseHandler = new HttpClientHandler();
    HttpMessageHandler handler = baseHandler;

    if (authOptions.Enabled)
    {
        var tokenProvider = sp.GetRequiredService<IAccessTokenProvider>();
        handler = new TokenAttachingHandler(tokenProvider, authOptions.MicrosoftEntra.Scopes)
        {
            InnerHandler = baseHandler,
        };
    }

    return new HttpClient(handler)
    {
        BaseAddress = new Uri(builder.HostEnvironment.BaseAddress),
    };
});

// Pomenovaný HTTP klient pre verejné Kyberware.Api (CORS musí byť nakonfigurované na API strane).
builder.Services.AddHttpClient("Kyberware.Api", (sp, client) =>
{
    var apiBase = builder.Configuration["ApiBaseUrl"] ?? builder.HostEnvironment.BaseAddress;
    client.BaseAddress = new Uri(apiBase);
});

// Aplikačné služby (klientske)
builder.Services.AddScoped<IConfigurationClient, ConfigurationClient>();

await builder.Build().RunAsync();
