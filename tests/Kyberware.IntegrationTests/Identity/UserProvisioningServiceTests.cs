using FluentAssertions;
using Kyberware.Application.Abstractions;
using Kyberware.Domain.Identity;
using Kyberware.Infrastructure.Identity;
using Kyberware.Infrastructure.Persistence.Sql;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Kyberware.IntegrationTests.Identity;

/// <summary>
/// Testy JIT provisioningu (ADR-0018) nad in-memory DbContextom: prvý login zakladá SuperAdmina,
/// ďalší login aktualizuje (LastLogin, zmena mena/e-mailu z Entra), deaktivované konto sa
/// neprihlási a nič sa mu neaktualizuje.
/// </summary>
public sealed class UserProvisioningServiceTests
{
    private sealed class FixedClock : IDateTimeProvider
    {
        public DateTimeOffset UtcNow { get; set; } = new(2026, 7, 3, 12, 0, 0, TimeSpan.Zero);
    }

    private static KyberwareDbContext CreateContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<KyberwareDbContext>()
            .UseInMemoryDatabase(dbName)
            .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking)
            .Options;
        return new KyberwareDbContext(options);
    }

    private static UserProvisioningService CreateService(KyberwareDbContext db, FixedClock clock)
        => new(db, clock, NullLogger<UserProvisioningService>.Instance);

    [Fact]
    public async Task Prvy_login_zalozi_aktivneho_SuperAdmina()
    {
        var dbName = Guid.NewGuid().ToString();
        using var db = CreateContext(dbName);
        var clock = new FixedClock();
        var oid = Guid.NewGuid();

        var result = await CreateService(db, clock)
            .UpsertOnLoginAsync(oid, "jan.novak@firma.sk", "Ján Novák");

        result.WasCreated.Should().BeTrue();
        result.IsActive.Should().BeTrue();

        var user = await db.Users.SingleAsync();
        user.EntraObjectId.Should().Be(oid);
        user.Email.Should().Be("jan.novak@firma.sk");
        user.DisplayName.Should().Be("Ján Novák");
        user.Role.Should().Be(UserRole.SuperAdmin, "zatiaľ je každý prihlásený root (ADR-0018)");
        user.IsActive.Should().BeTrue();
        user.CreatedAtUtc.Should().Be(clock.UtcNow);
        user.LastLoginAtUtc.Should().Be(clock.UtcNow);
    }

    [Fact]
    public async Task Dalsi_login_aktualizuje_LastLogin_a_prevezme_zmeny_z_Entra()
    {
        var dbName = Guid.NewGuid().ToString();
        using var db = CreateContext(dbName);
        var clock = new FixedClock();
        var service = CreateService(db, clock);
        var oid = Guid.NewGuid();

        await service.UpsertOnLoginAsync(oid, "stare@firma.sk", "Staré Meno");
        clock.UtcNow = clock.UtcNow.AddDays(1);

        var result = await service.UpsertOnLoginAsync(oid, "nove@firma.sk", "Nové Meno");

        result.WasCreated.Should().BeFalse();
        result.IsActive.Should().BeTrue();

        var user = await db.Users.SingleAsync();
        user.Email.Should().Be("nove@firma.sk", "Entra je zdroj pravdy pre e-mail");
        user.DisplayName.Should().Be("Nové Meno");
        user.LastLoginAtUtc.Should().Be(clock.UtcNow);
        user.UpdatedAtUtc.Should().Be(clock.UtcNow);
        (await db.Users.CountAsync()).Should().Be(1, "identita je kotvená na oid — žiadny duplikát");
    }

    [Fact]
    public async Task Subeh_dvoch_prvych_loginov_nespadne_a_nevytvori_duplikat()
    {
        var dbName = Guid.NewGuid().ToString();
        var oid = Guid.NewGuid();
        var clock = new FixedClock();

        // Kontexty musia zdieľať interný service provider — inak má každý vlastnú „tabuľku"
        // v InMemory store a unique index by sa medzi nimi nevynucoval.
        using var efProvider = new ServiceCollection()
            .AddEntityFrameworkInMemoryDatabase()
            .BuildServiceProvider();

        KyberwareDbContext CreateSharedContext(RivalInsertInterceptor? interceptor = null)
        {
            var builder = new DbContextOptionsBuilder<KyberwareDbContext>()
                .UseInMemoryDatabase(dbName)
                .UseInternalServiceProvider(efProvider)
                .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking);
            if (interceptor is not null)
            {
                builder.AddInterceptors(interceptor);
            }

            return new KyberwareDbContext(builder.Options);
        }

        // Interceptor simuluje súbeh: tesne pred naším insertom vloží ten istý oid „súbežný"
        // request a zhodí náš SaveChanges DbUpdateException-om — presne to, čo by na reálnom
        // SQL urobil unique index na EntraObjectId (InMemory provider unique indexy nevynucuje,
        // preto výnimku hádže interceptor). Služba musí prežiť update vetvou namiesto 500.
        var interceptor = new RivalInsertInterceptor(() => CreateSharedContext(), oid, clock.UtcNow);
        using var db = CreateSharedContext(interceptor);

        var result = await CreateService(db, clock).UpsertOnLoginAsync(oid, "jan@firma.sk", "Ján");

        result.IsActive.Should().BeTrue();
        result.WasCreated.Should().BeFalse("záznam medzitým vložil súbežný request — my sme prešli na update");

        using var verify = CreateSharedContext();
        (await verify.Users.CountAsync()).Should().Be(1, "unique index nesmie pustiť duplikát");
    }

    private sealed class RivalInsertInterceptor : SaveChangesInterceptor
    {
        private readonly Func<KyberwareDbContext> _contextFactory;
        private readonly Guid _oid;
        private readonly DateTimeOffset _now;
        private bool _fired;

        public RivalInsertInterceptor(Func<KyberwareDbContext> contextFactory, Guid oid, DateTimeOffset now)
        {
            _contextFactory = contextFactory;
            _oid = oid;
            _now = now;
        }

        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            if (!_fired)
            {
                _fired = true;
                using var rival = _contextFactory(); // bez interceptora — čistý „súbežný" insert
                rival.Users.Add(new User
                {
                    Id = Guid.NewGuid(),
                    EntraObjectId = _oid,
                    Email = "jan@firma.sk",
                    DisplayName = "Ján",
                    Role = UserRole.SuperAdmin,
                    IsActive = true,
                    CreatedAtUtc = _now,
                    LastLoginAtUtc = _now,
                });
                await rival.SaveChangesAsync(cancellationToken);

                throw new DbUpdateException(
                    "Simulovaný unique index conflict na EntraObjectId (správanie reálneho SQL Servera).");
            }

            return await base.SavingChangesAsync(eventData, result, cancellationToken);
        }
    }

    [Fact]
    public async Task Deaktivovane_konto_sa_neprihlasi_a_nic_sa_neaktualizuje()
    {
        var dbName = Guid.NewGuid().ToString();
        using var db = CreateContext(dbName);
        var clock = new FixedClock();
        var service = CreateService(db, clock);
        var oid = Guid.NewGuid();

        await service.UpsertOnLoginAsync(oid, "user@firma.sk", "Používateľ");
        var firstLogin = clock.UtcNow;

        var tracked = await db.Users.AsTracking().SingleAsync();
        tracked.IsActive = false;
        await db.SaveChangesAsync();

        clock.UtcNow = clock.UtcNow.AddDays(1);
        var result = await service.UpsertOnLoginAsync(oid, "user@firma.sk", "Používateľ");

        result.IsActive.Should().BeFalse("deaktivované konto nesmie dostať login");
        result.WasCreated.Should().BeFalse();

        var user = await db.Users.SingleAsync();
        user.LastLoginAtUtc.Should().Be(firstLogin, "neúspešný login sa nezaznamenáva ako prihlásenie");
    }
}
