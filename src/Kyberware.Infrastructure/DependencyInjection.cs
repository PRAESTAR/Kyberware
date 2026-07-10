using Kyberware.Application.Abstractions;
using Kyberware.Infrastructure.Identity;
using Kyberware.Infrastructure.Persistence.Mongo;
using Kyberware.Infrastructure.Persistence.Sql;
using Kyberware.Infrastructure.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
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

        // MS SQL prostredníctvom EF Core (centrálny config: Database:SqlServer:ConnectionString).
        // Pooling DbContextov (znovupoužitie inštancií) + NoTracking ako default — výkonový základ
        // pre cieľovú záťaž (1000 súčasných / 1M registrovaných), viď ADR-0015. Zápisy si vyžiadajú
        // sledovanie explicitne cez `.AsTracking()` (alebo Add/Update/Remove).
        var sqlConnection = configuration["Database:SqlServer:ConnectionString"]
            ?? throw new InvalidOperationException("Database:SqlServer:ConnectionString nie je nastavený.");

        services.AddDbContextPool<KyberwareDbContext>(options =>
            options
                .UseSqlServer(sqlConnection, sql => sql.EnableRetryOnFailure(maxRetryCount: 5))
                .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking));

        // MongoDB
        services.Configure<MongoOptions>(configuration.GetSection(MongoOptions.SectionName));
        services.AddSingleton<MongoContext>();

        // Čas
        services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();

        // Identita — JIT provisioning používateľov pri SSO logine (ADR-0018). Pri JWT Bearer
        // (ADR-0019) beží pri každom requeste s tokenom → krátkodobá cache, aby každé API volanie
        // nerobilo SELECT + UPDATE (viď CachedUserProvisioningService).
        services.AddMemoryCache();
        services.AddScoped<UserProvisioningService>();
        services.AddScoped<IUserProvisioningService>(sp => new CachedUserProvisioningService(
            sp.GetRequiredService<UserProvisioningService>(),
            sp.GetRequiredService<IMemoryCache>()));

        // Administrácia používateľov pre admin API (endpointy sú tenké adaptéry, ADR-0018).
        services.AddScoped<IUserAdminService, UserAdminService>();

        // HTTP klient s Polly pre externé integrácie (príprava — handlery a klienti sa pridajú podľa integrácií)
        services.AddHttpClient();

        return services;
    }
}
