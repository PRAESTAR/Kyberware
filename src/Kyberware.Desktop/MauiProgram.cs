using System.Reflection;
using Kyberware.Client;
using Kyberware.Client.Api;
using Kyberware.Client.Auth;
using Kyberware.Client.Configuration;
using Kyberware.Client.Http;
using Kyberware.Client.Offline;
using Kyberware.Client.Update;
using Kyberware.Desktop.Auth;
using Kyberware.Desktop.Configuration;
using Kyberware.Desktop.Offline;
using Kyberware.Desktop.Update;
using Microsoft.Extensions.Logging;
using Velopack;

namespace Kyberware.Desktop;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        // Velopack hooky (install/uninstall/update) musia bežať ako prvé — pri bežnom štarte
        // je to no-op, počas inštalácie/aktualizácie proces obslúži hook a skončí (ADR-0020).
        VelopackApp.Build().Run();

        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
            });

        builder.Services.AddMauiBlazorWebView();

        // Načítanie lokálnej konfigurácie je synchrónne pri štarte (rýchle lokálne I/O) —
        // GetAwaiter().GetResult() je tu jediné bezpečné miesto, MauiProgram nemá async entry point.
        var clientOptions = ClientOptionsLoader.LoadAsync().GetAwaiter().GetResult();
        builder.Services.AddSingleton(clientOptions);

        builder.Services.AddSingleton<MsalAccessTokenProvider>();
        builder.Services.AddSingleton<IAccessTokenProvider>(sp => sp.GetRequiredService<MsalAccessTokenProvider>());

        var clientVersion = ClientBuildInfo.GetVersion(Assembly.GetExecutingAssembly());
        builder.Services.AddTransient(_ => new ClientVersionHandler(clientVersion));
        builder.Services.AddTransient<TokenAttachingHandler>();

        builder.Services
            .AddHttpClient<IKyberwareApiClient, KyberwareApiClient>((sp, client) =>
            {
                var options = sp.GetRequiredService<ClientOptions>();
                if (!string.IsNullOrWhiteSpace(options.ApiBaseUrl))
                {
                    client.BaseAddress = new Uri(options.ApiBaseUrl);
                }
            })
            .AddHttpMessageHandler<ClientVersionHandler>()
            .AddHttpMessageHandler<TokenAttachingHandler>();

        // Offline read-only cache (ADR-0019 bod 5) — LiteDB súbor šifrovaný heslom chráneným DPAPI.
        var offlineCacheDirectory = Path.Combine(FileSystem.AppDataDirectory, "offline-cache");
        var offlineCacheKeyPath = Path.Combine(offlineCacheDirectory, "cache.key");
        var offlineCacheDbPath = Path.Combine(offlineCacheDirectory, "cache.db");
        var offlineCacheKey = DpapiKeyProtector.GetOrCreateDataKey(offlineCacheKeyPath);
        builder.Services.AddSingleton<IOfflineCache>(_ => new LiteDbOfflineCache(offlineCacheDbPath, offlineCacheKey));
        builder.Services.AddSingleton<OfflineAwareApplicationInfoProvider>();

        // Auto-update (ADR-0020): tichý download na pozadí + chip „Reštartovať" (UpdatePill.razor).
        // Pri vývoji / bez feedu je zdroj nepodporovaný a flow ostáva Disabled.
        builder.Services.AddSingleton<IClientUpdateSource>(_ => new VelopackUpdateSource(clientOptions.UpdateFeedUrl));
        builder.Services.AddSingleton(sp => new ClientUpdateService(
            sp.GetRequiredService<IClientUpdateSource>(), TimeProvider.System));

#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
