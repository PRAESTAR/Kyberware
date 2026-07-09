namespace Kyberware.Api.ClientCompatibility;

/// <summary>
/// Kontrola kompatibility natívneho klienta (desktop/mobil) s verziou API (ADR-0019 bod 4).
/// Klient vlastnú verziu posiela v hlavičke <c>X-Client-Version</c>; ak je nižšia než
/// <c>Client:MinSupportedVersion</c> (config), vráti <c>426 Upgrade Required</c> namiesto
/// tichého zlyhania. Bez hlavičky sa kontrola preskočí — nedotýka sa volaní bez nej
/// (napr. server-to-server integrácie, ktoré pojem „klient" nemajú).
/// </summary>
public static class ClientCompatibilityMiddlewareExtensions
{
    public static IApplicationBuilder UseKyberwareClientCompatibility(
        this IApplicationBuilder app,
        string? minSupportedVersion)
    {
        if (string.IsNullOrWhiteSpace(minSupportedVersion))
        {
            return app; // funkcia vypnutá, kým nie je nastavená minimálna verzia
        }

        if (!TryParseVersion(minSupportedVersion, out var minVersion))
        {
            throw new InvalidOperationException(
                $"Client:MinSupportedVersion '{minSupportedVersion}' nie je platné SemVer (major.minor.patch).");
        }

        return app.Use(async (context, next) =>
        {
            var clientVersionHeader = context.Request.Headers["X-Client-Version"].ToString();
            if (!string.IsNullOrWhiteSpace(clientVersionHeader)
                && TryParseVersion(clientVersionHeader, out var clientVersion)
                && clientVersion < minVersion)
            {
                context.Response.StatusCode = StatusCodes.Status426UpgradeRequired;
                await context.Response.WriteAsJsonAsync(new
                {
                    error = "client_upgrade_required",
                    message = $"Klient verzie {clientVersionHeader} už nie je podporovaný. " +
                        $"Minimálna podporovaná verzia je {minSupportedVersion}.",
                    minSupportedVersion,
                });
                return;
            }

            await next(context);
        });
    }

    // SemVer suffix (-rc.1 a pod.) sa pre porovnanie major.minor.patch odstráni — System.Version
    // ho neparsuje, no pre kompatibilitný gate stačí porovnanie číselnej časti.
    private static bool TryParseVersion(string value, out Version version)
    {
        var dashIndex = value.IndexOf('-', StringComparison.Ordinal);
        var core = dashIndex >= 0 ? value[..dashIndex] : value;
        return Version.TryParse(core, out version!);
    }
}
