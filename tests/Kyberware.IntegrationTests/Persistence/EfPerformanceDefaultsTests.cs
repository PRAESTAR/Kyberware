using FluentAssertions;
using Kyberware.Infrastructure;
using Kyberware.Infrastructure.Persistence.Sql;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Kyberware.IntegrationTests.Persistence;

/// <summary>
/// Overuje výkonový základ EF Core (ADR-0015): DbContext sa registruje s **NoTracking** ako
/// default (čítania nedržia change-tracker stav). Bez pripojenia k DB — len rezolúcia z DI.
/// </summary>
public sealed class EfPerformanceDefaultsTests
{
    [Fact]
    public void DbContext_ma_NoTracking_ako_default()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Database:SqlServer:ConnectionString"] = "Server=(localdb)\\MSSQLLocalDB;Database=Kyberware;Trusted_Connection=True;",
                ["Database:Mongo:ConnectionString"] = "mongodb://localhost:27017",
                ["Database:Mongo:Database"] = "Kyberware",
            })
            .Build();

        var provider = new ServiceCollection()
            .AddSingleton<IConfiguration>(configuration)
            .AddKyberwareInfrastructure(configuration)
            .BuildServiceProvider();

        using var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<KyberwareDbContext>();

        context.ChangeTracker.QueryTrackingBehavior.Should().Be(QueryTrackingBehavior.NoTracking);
    }
}
