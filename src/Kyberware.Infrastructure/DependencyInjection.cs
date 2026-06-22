using Kyberware.Application.Abstractions;
using Kyberware.Infrastructure.Persistence.Mongo;
using Kyberware.Infrastructure.Persistence.Sql;
using Kyberware.Infrastructure.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Kyberware.Infrastructure;

/// <summary>
/// Registrácia služieb infraštruktúrnej vrstvy: MS SQL (EF Core), MongoDB, čas a integrácie.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddKyberwareInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        // MS SQL prostredníctvom EF Core (centrálny config: Database:SqlServer:ConnectionString)
        var sqlConnection = configuration["Database:SqlServer:ConnectionString"]
            ?? throw new InvalidOperationException("Database:SqlServer:ConnectionString nie je nastavený.");

        services.AddDbContext<KyberwareDbContext>(options =>
            options.UseSqlServer(sqlConnection, sql =>
            {
                sql.EnableRetryOnFailure(maxRetryCount: 5);
            }));

        // MongoDB
        services.Configure<MongoOptions>(configuration.GetSection(MongoOptions.SectionName));
        services.AddSingleton<MongoContext>();

        // Čas
        services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();

        // HTTP klient s Polly pre externé integrácie (príprava — handlery a klienti sa pridajú podľa integrácií)
        services.AddHttpClient();

        return services;
    }
}
