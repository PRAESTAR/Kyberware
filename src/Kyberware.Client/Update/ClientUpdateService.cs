namespace Kyberware.Client.Update;

/// <summary>
/// Update flow klienta (ADR-0020) — UX presne ako Claude appka: feed sa kontroluje na pozadí,
/// nová verzia sa **ticho stiahne** a používateľovi sa až potom ukáže nenápadný chip
/// „Aktualizácia pripravená · Reštartovať". Nikdy nezasahuje do práce — apply sa deje výhradne
/// kliknutím na chip (reštart do novej verzie).
/// </summary>
/// <remarks>
/// Fail-open: chyba pri kontrole/sťahovaní (server nedostupný, appka offline) flow nezhodí —
/// stav sa vráti na <see cref="ClientUpdateState.Idle"/> a ďalší tik časovača to skúsi znova.
/// Rovnaká doktrína ako offline cache (klient nesmie spadnúť pre vedľajšiu funkciu).
/// </remarks>
public sealed class ClientUpdateService : IDisposable
{
    /// <summary>Interval periodickej kontroly feedu — 4 h (prvá kontrola hneď pri štarte).</summary>
    public static readonly TimeSpan DefaultCheckInterval = TimeSpan.FromHours(4);

    private readonly IClientUpdateSource _source;
    private readonly TimeProvider _timeProvider;
    private readonly TimeSpan _checkInterval;
    private ITimer? _timer;
    private int _checking;
    private bool _started;

    public ClientUpdateService(IClientUpdateSource source, TimeProvider timeProvider, TimeSpan? checkInterval = null)
    {
        _source = source ?? throw new ArgumentNullException(nameof(source));
        _timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
        _checkInterval = checkInterval ?? DefaultCheckInterval;
    }

    /// <summary>Aktuálny stav flow — UI naň reaguje cez <see cref="StateChanged"/>.</summary>
    public ClientUpdateState State { get; private set; } = ClientUpdateState.Disabled;

    /// <summary>Verzia čakajúca na reštart (len v stave <see cref="ClientUpdateState.Ready"/>).</summary>
    public string? AvailableVersion { get; private set; }

    /// <summary>Vyvolané pri každej zmene <see cref="State"/> (UI si prekreslí chip).</summary>
    public event Action? StateChanged;

    /// <summary>
    /// Spustí flow: okamžitá kontrola + periodický časovač. Idempotentné (druhé volanie nič nerobí).
    /// Pri behu mimo inštalácie / bez feedu ostáva <see cref="ClientUpdateState.Disabled"/>.
    /// </summary>
    public void Start()
    {
        if (_started)
        {
            return;
        }

        _started = true;

        if (!_source.IsSupported)
        {
            return;
        }

        SetState(ClientUpdateState.Idle);
        _timer = _timeProvider.CreateTimer(
            static state => _ = ((ClientUpdateService)state!).CheckNowAsync(),
            this, TimeSpan.Zero, _checkInterval);
    }

    /// <summary>
    /// Jedna kontrola feedu (+ tiché stiahnutie, ak je čo). Volá časovač; testy priamo.
    /// Súbežné volania sa preskakujú; po stave <see cref="ClientUpdateState.Ready"/> sa už nekontroluje.
    /// </summary>
    public async Task CheckNowAsync(CancellationToken cancellationToken = default)
    {
        if (!_source.IsSupported || State == ClientUpdateState.Ready)
        {
            return;
        }

        if (Interlocked.Exchange(ref _checking, 1) == 1)
        {
            return;
        }

        try
        {
            SetState(ClientUpdateState.Checking);

            var version = await _source.CheckForUpdateAsync(cancellationToken).ConfigureAwait(false);
            if (version is null)
            {
                SetState(ClientUpdateState.Idle);
                return;
            }

            SetState(ClientUpdateState.Downloading);
            await _source.DownloadAsync(cancellationToken).ConfigureAwait(false);

            AvailableVersion = version;
            SetState(ClientUpdateState.Ready);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Fail-open: offline / nedostupný feed nie je chyba appky — skúsi sa ďalší tik.
            SetState(ClientUpdateState.Idle);
        }
        finally
        {
            Interlocked.Exchange(ref _checking, 0);
        }
    }

    /// <summary>Klik na chip: aplikuje aktualizáciu a reštartuje appku. Mimo Ready no-op.</summary>
    public void ApplyAndRestart()
    {
        if (State != ClientUpdateState.Ready)
        {
            return;
        }

        _source.ApplyAndRestart();
    }

    public void Dispose() => _timer?.Dispose();

    private void SetState(ClientUpdateState state)
    {
        if (State == state)
        {
            return;
        }

        State = state;
        StateChanged?.Invoke();
    }
}
