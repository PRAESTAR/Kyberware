using System.Text.Json;
using Kyberware.Client.Configuration;

namespace Kyberware.Desktop.Configuration;

/// <summary>
/// Načíta lokálnu konfiguráciu klienta. Najprv skúsi zapisovateľný override v
/// <see cref="FileSystem.AppDataDirectory"/> (sem zapíše hodnoty inštalačný wizard, ADR-0019 bod 3),
/// inak padne späť na balíčkový <c>clientsettings.json</c> s prázdnymi placeholdermi.
/// </summary>
public static class ClientOptionsLoader
{
    private const string FileName = "clientsettings.json";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    public static async Task<ClientOptions> LoadAsync(CancellationToken cancellationToken = default)
    {
        var overridePath = Path.Combine(FileSystem.AppDataDirectory, FileName);

        try
        {
            if (File.Exists(overridePath))
            {
                await using var overrideStream = File.OpenRead(overridePath);
                return await ParseAsync(overrideStream, cancellationToken).ConfigureAwait(false) ?? ClientOptions.Empty;
            }

            await using var bundledStream = await FileSystem.OpenAppPackageFileAsync(FileName).ConfigureAwait(false);
            return await ParseAsync(bundledStream, cancellationToken).ConfigureAwait(false) ?? ClientOptions.Empty;
        }
        catch (Exception ex) when (ex is IOException or JsonException or FileNotFoundException)
        {
            return ClientOptions.Empty;
        }
    }

    /// <summary>Zapíše override konfigurácie (volá inštalačný/nastavovací wizard, ADR-0019 bod 3).</summary>
    public static async Task SaveOverrideAsync(ClientOptions options, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);

        var overridePath = Path.Combine(FileSystem.AppDataDirectory, FileName);
        await using var stream = File.Create(overridePath);
        await JsonSerializer.SerializeAsync(stream, options, JsonOptions, cancellationToken).ConfigureAwait(false);
    }

    private static async Task<ClientOptions?> ParseAsync(Stream stream, CancellationToken cancellationToken)
        => await JsonSerializer.DeserializeAsync<ClientOptions>(stream, JsonOptions, cancellationToken).ConfigureAwait(false);
}
