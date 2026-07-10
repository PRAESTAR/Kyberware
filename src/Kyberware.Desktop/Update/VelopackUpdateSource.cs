using Kyberware.Client.Update;
using Velopack;
using Velopack.Sources;

namespace Kyberware.Desktop.Update;

/// <summary>
/// <see cref="IClientUpdateSource"/> nad Velopack <see cref="UpdateManager"/> (ADR-0020).
/// Feed je URL/UNC na interný IIS priečinok s vydaniami (žiadny cloud store, ADR-0005).
/// </summary>
/// <remarks>
/// Pri behu mimo Velopack inštalácie (vývoj cez <c>dotnet run</c>, holé <c>dotnet publish</c>
/// kopírovanie) je <see cref="IsSupported"/> <c>false</c> a flow sa vôbec nespustí — appka sa
/// nemá ako sama vymeniť. Rovnako pri prázdnom feede (testovacia inštalácia bez update servera).
/// </remarks>
public sealed class VelopackUpdateSource : IClientUpdateSource
{
    private readonly UpdateManager? _manager;
    private UpdateInfo? _pending;

    public VelopackUpdateSource(string? feedUrl)
    {
        if (string.IsNullOrWhiteSpace(feedUrl))
        {
            return;
        }

        try
        {
            _manager = new UpdateManager(new SimpleWebSource(feedUrl));
        }
        catch (Exception ex) when (ex is ArgumentException or UriFormatException)
        {
            // Zlá adresa feedu nesmie zhodiť appku pri štarte — update ostane vypnutý.
            _manager = null;
        }
    }

    public bool IsSupported => _manager?.IsInstalled == true;

    public async Task<string?> CheckForUpdateAsync(CancellationToken cancellationToken = default)
    {
        if (_manager is null)
        {
            return null;
        }

        _pending = await _manager.CheckForUpdatesAsync().ConfigureAwait(false);
        return _pending?.TargetFullRelease.Version.ToString();
    }

    public async Task DownloadAsync(CancellationToken cancellationToken = default)
    {
        if (_manager is null || _pending is null)
        {
            return;
        }

        await _manager.DownloadUpdatesAsync(_pending, cancelToken: cancellationToken).ConfigureAwait(false);
    }

    public void ApplyAndRestart()
    {
        if (_manager is null || _pending is null)
        {
            return;
        }

        _manager.ApplyUpdatesAndRestart(_pending);
    }
}
