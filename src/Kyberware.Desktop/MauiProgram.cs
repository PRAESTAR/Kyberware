using System.Reflection;
using System.Runtime.InteropServices;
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
using Microsoft.Maui.LifecycleEvents;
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
                fonts.AddFont("NotoSans.ttf", "NotoSans");
            })
#if WINDOWS
            // Ikona na taskbare pre **unpackaged** WinUI 3 (WindowsPackageType=None): appka nemá
            // MSIX manifest s ikonami, takže Windows si ju na taskbare nemá odkiaľ vziať a zobrazí
            // zástupnú. MAUI si v konštruktore okna ťahá len 32×32 z .exe (rieši titulok/Alt+Tab,
            // nie taskbar) — taskbar sa nastavuje samostatne cez SetTaskbarIcon (Windows App SDK
            // 1.7+). OnWindowCreated beží až po MAUI konštruktore a pred Activate, takže vyhráva.
            .ConfigureLifecycleEvents(events => events.AddWindows(windows => windows.OnWindowCreated(window =>
            {
                // Multi-size .ico (16–256) kopírovaný vedľa .exe — ostrý v každej veľkosti.
                var iconPath = Path.Combine(AppContext.BaseDirectory, "kyberware.ico");
                if (!File.Exists(iconPath))
                {
                    // Chýbajúci súbor by SetIcon zhodil výnimkou a appka by nenaštartovala;
                    // ikona je kozmetika, nie dôvod na pád (rovnaká fail-open doktrína ako inde).
                    return;
                }

                var appWindow = window.AppWindow;
                appWindow.SetIcon(iconPath);
                appWindow.SetTaskbarIcon(iconPath);

                // Hranatý dizajnový jazyk appky (viď wwwroot/app.css) — Windows 11 by inak cez DWM
                // automaticky zaoblil rohy okna nad hranatým obsahom. DWMWA_WINDOW_CORNER_PREFERENCE
                // je dostupný len od Windows 11 (build 22000+); na staršom Windowe volanie zlyhá
                // potichu (fail-open, rovnaká doktrína ako pri ikone vyššie) a okno má default rohy.
                var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(window);
                var cornerPreference = DwmWindowCornerPreference.DoNotRound;
                NativeMethods.DwmSetWindowAttribute(
                    hwnd,
                    DwmWindowAttribute.WindowCornerPreference,
                    ref cornerPreference,
                    sizeof(DwmWindowCornerPreference));
            })))
#endif
            ;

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

#if WINDOWS
/// <summary>P/Invoke na dwmapi.dll pre <see cref="DwmWindowAttribute.WindowCornerPreference"/> — žiadny
/// spravovaný ekvivalent vo Windows App SDK, štandardný spôsob pre WinUI 3 desktop appky.</summary>
internal static class NativeMethods
{
    [DllImport("dwmapi.dll")]
    public static extern int DwmSetWindowAttribute(
        nint hwnd,
        DwmWindowAttribute attribute,
        ref DwmWindowCornerPreference value,
        int cbAttribute);
}

internal enum DwmWindowAttribute
{
    WindowCornerPreference = 33,
}

internal enum DwmWindowCornerPreference
{
    Default = 0,
    DoNotRound = 1,
    Round = 2,
    RoundSmall = 3,
}
#endif
