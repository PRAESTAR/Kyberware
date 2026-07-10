using FluentAssertions;
using Kyberware.Client.Update;

namespace Kyberware.UnitTests.Client;

/// <summary>
/// ADR-0020 — update flow klienta: tichý download na pozadí, chip až po stiahnutí, fail-open
/// pri nedostupnom feede a žiadny beh mimo inštalácie.
/// </summary>
public sealed class ClientUpdateServiceTests
{
    private sealed class FakeUpdateSource : IClientUpdateSource
    {
        public bool IsSupported { get; init; } = true;

        public string? NextVersion { get; set; }

        public Exception? CheckThrows { get; set; }

        public int Checks { get; private set; }

        public int Downloads { get; private set; }

        public int Applies { get; private set; }

        public Task<string?> CheckForUpdateAsync(CancellationToken cancellationToken = default)
        {
            Checks++;
            return CheckThrows is not null ? Task.FromException<string?>(CheckThrows) : Task.FromResult(NextVersion);
        }

        public Task DownloadAsync(CancellationToken cancellationToken = default)
        {
            Downloads++;
            return Task.CompletedTask;
        }

        public void ApplyAndRestart() => Applies++;
    }

    private static ClientUpdateService Service(FakeUpdateSource source) =>
        new(source, TimeProvider.System, checkInterval: TimeSpan.FromHours(1));

    [Fact]
    public void Mimo_instalacie_alebo_bez_feedu_ostava_Disabled()
    {
        var source = new FakeUpdateSource { IsSupported = false, NextVersion = "9.9.9" };
        using var service = Service(source);

        service.Start();

        service.State.Should().Be(ClientUpdateState.Disabled);
        source.Checks.Should().Be(0, "bez podpory sa feed vôbec nekontaktuje");
    }

    [Fact]
    public async Task Nova_verzia_sa_ticho_stiahne_a_stav_je_Ready()
    {
        var source = new FakeUpdateSource { NextVersion = "1.1.0" };
        using var service = Service(source);
        var states = new List<ClientUpdateState>();
        service.StateChanged += () => states.Add(service.State);

        await service.CheckNowAsync();

        service.State.Should().Be(ClientUpdateState.Ready);
        service.AvailableVersion.Should().Be("1.1.0");
        source.Downloads.Should().Be(1);
        states.Should().ContainInOrder(
            ClientUpdateState.Checking, ClientUpdateState.Downloading, ClientUpdateState.Ready);
        source.Applies.Should().Be(0, "apply sa deje výhradne kliknutím používateľa (chip), nikdy automaticky");
    }

    [Fact]
    public async Task Ziadna_nova_verzia_znamena_Idle_a_dalsi_pokus_je_mozny()
    {
        var source = new FakeUpdateSource { NextVersion = null };
        using var service = Service(source);

        await service.CheckNowAsync();
        service.State.Should().Be(ClientUpdateState.Idle);

        await service.CheckNowAsync();
        source.Checks.Should().Be(2, "v Idle sa pri ďalšom tiku kontroluje znova");
    }

    [Fact]
    public async Task Chyba_feedu_je_fail_open_a_neskonci_v_rozbitom_stave()
    {
        var source = new FakeUpdateSource { CheckThrows = new HttpRequestException("feed nedostupný") };
        using var service = Service(source);

        var act = () => service.CheckNowAsync();

        await act.Should().NotThrowAsync("offline klient nesmie spadnúť pre update");
        service.State.Should().Be(ClientUpdateState.Idle, "ďalší tik časovača to skúsi znova");
    }

    [Fact]
    public async Task Po_Ready_sa_uz_nekontroluje_a_Apply_ide_do_zdroja()
    {
        var source = new FakeUpdateSource { NextVersion = "1.1.0" };
        using var service = Service(source);
        await service.CheckNowAsync();

        await service.CheckNowAsync(); // tik časovača po Ready
        source.Checks.Should().Be(1, "stiahnutá verzia čaká na reštart, feed sa už nekontaktuje");

        service.ApplyAndRestart();
        source.Applies.Should().Be(1);
    }

    [Fact]
    public void Apply_mimo_Ready_je_noop()
    {
        var source = new FakeUpdateSource();
        using var service = Service(source);

        service.ApplyAndRestart();

        source.Applies.Should().Be(0);
    }

    [Fact]
    public void Start_je_idempotentny()
    {
        var source = new FakeUpdateSource { NextVersion = null };
        using var service = Service(source);

        service.Start();
        service.Start();

        service.State.Should().Be(ClientUpdateState.Idle);
    }
}
