using FluentAssertions;
using Kyberware.Shared.Configuration;

namespace Kyberware.UnitTests.Configuration;

/// <summary>
/// Testy fail-fast validátora centrálnej konfigurácie (<see cref="KyberwareOptionsValidator"/>):
/// happy path + každé povinné pole zvlášť + viac chýb naraz.
/// </summary>
public sealed class KyberwareOptionsValidatorTests
{
    private static readonly KyberwareOptionsValidator Validator = new();

    private static KyberwareOptions Build(
        string appName = "Kyberware",
        string sql = "Server=.;Database=Kyberware;Trusted_Connection=True",
        string mongoConn = "mongodb://localhost:27017",
        string mongoDb = "Kyberware") => new()
    {
        Application = new ApplicationOptions { Name = appName },
        Database = new DatabaseOptions
        {
            SqlServer = new SqlServerOptions { ConnectionString = sql },
            Mongo = new MongoConnectionOptions { ConnectionString = mongoConn, Database = mongoDb },
        },
    };

    [Fact]
    public void Platna_konfiguracia_prejde()
    {
        var result = Validator.Validate(null, Build());

        result.Succeeded.Should().BeTrue();
    }

    [Fact]
    public void Chybajuci_Application_Name_zlyha()
    {
        var result = Validator.Validate(null, Build(appName: "  "));

        result.Failed.Should().BeTrue();
        result.Failures.Should().Contain(f => f.Contains("Application:Name"));
    }

    [Fact]
    public void Chybajuci_SqlServer_connection_string_zlyha()
    {
        var result = Validator.Validate(null, Build(sql: string.Empty));

        result.Failed.Should().BeTrue();
        result.Failures.Should().Contain(f => f.Contains("Database:SqlServer:ConnectionString"));
    }

    [Fact]
    public void Chybajuce_Mongo_polia_zlyhaju()
    {
        var result = Validator.Validate(null, Build(mongoConn: string.Empty, mongoDb: string.Empty));

        result.Failed.Should().BeTrue();
        result.Failures.Should().Contain(f => f.Contains("Database:Mongo:ConnectionString"));
        result.Failures.Should().Contain(f => f.Contains("Database:Mongo:Database"));
    }

    [Fact]
    public void Prazdna_konfiguracia_vrati_viac_chyb()
    {
        var result = Validator.Validate(null, Build(appName: string.Empty, sql: string.Empty, mongoConn: string.Empty, mongoDb: string.Empty));

        result.Failed.Should().BeTrue();
        result.Failures.Should().HaveCountGreaterThanOrEqualTo(4);
    }
}
