using FluentAssertions;
using Kyberware.Application.Abstractions;
using Kyberware.Domain.Identity;
using Kyberware.Infrastructure.Identity;
using Kyberware.Infrastructure.Persistence.Sql;
using Microsoft.EntityFrameworkCore;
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
