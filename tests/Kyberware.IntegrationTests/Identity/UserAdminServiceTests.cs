using FluentAssertions;
using Kyberware.Application.Abstractions;
using Kyberware.Domain.Identity;
using Kyberware.Infrastructure.Identity;
using Kyberware.Infrastructure.Persistence.Sql;
using Microsoft.EntityFrameworkCore;

namespace Kyberware.IntegrationTests.Identity;

/// <summary>
/// Testy stránkovaného výpisu používateľov (ADR-0018) nad in-memory DbContextom: clamp vstupov
/// (stránkovanie je povinné a ohraničené, ADR-0008), triedenie podľa mena a projekcia do DTO.
/// Set-based zápisy (aktivácia/výmaz cez ExecuteUpdate/ExecuteDelete) sú relational-only —
/// InMemory provider ich nepodporuje, kryje ich produkčná SQL cesta.
/// </summary>
public sealed class UserAdminServiceTests
{
    private sealed class FixedClock : IDateTimeProvider
    {
        public DateTimeOffset UtcNow { get; } = new(2026, 7, 10, 8, 0, 0, TimeSpan.Zero);
    }

    private static KyberwareDbContext CreateContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<KyberwareDbContext>()
            .UseInMemoryDatabase(dbName)
            .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking)
            .Options;
        return new KyberwareDbContext(options);
    }

    private static User CreateUser(string displayName) => new()
    {
        Id = Guid.NewGuid(),
        EntraObjectId = Guid.NewGuid(),
        Email = $"{displayName.ToLowerInvariant()}@firma.sk",
        DisplayName = displayName,
        IsActive = true,
        CreatedAtUtc = DateTimeOffset.UtcNow,
    };

    [Fact]
    public async Task Vypis_je_triedeny_podla_mena_a_stranakovany()
    {
        var dbName = Guid.NewGuid().ToString();
        using var db = CreateContext(dbName);
        db.Users.AddRange(CreateUser("Cecil"), CreateUser("Adam"), CreateUser("Beata"));
        await db.SaveChangesAsync();

        var page = await new UserAdminService(db, new FixedClock())
            .GetPageAsync(page: 1, pageSize: 2, CancellationToken.None);

        page.TotalCount.Should().Be(3);
        page.Items.Select(u => u.DisplayName).Should().ContainInOrder("Adam", "Beata");
        page.Items.Should().HaveCount(2, "pageSize ohraničuje stránku");
    }

    [Fact]
    public async Task Vstupy_su_clampnute_na_bezpecne_hranice()
    {
        var dbName = Guid.NewGuid().ToString();
        using var db = CreateContext(dbName);
        db.Users.Add(CreateUser("Adam"));
        await db.SaveChangesAsync();

        var service = new UserAdminService(db, new FixedClock());

        var podTeciacePage = await service.GetPageAsync(page: -5, pageSize: 0, CancellationToken.None);
        podTeciacePage.Page.Should().Be(1, "page < 1 sa clampne na 1");
        podTeciacePage.PageSize.Should().Be(1, "pageSize < 1 sa clampne na 1");

        var pretekajucePage = await service.GetPageAsync(page: 1, pageSize: 10_000, CancellationToken.None);
        pretekajucePage.PageSize.Should().Be(100, "pageSize je ohraničené maximom (ADR-0008 — žiadne neohraničené zoznamy)");
    }
}
