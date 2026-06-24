using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Kyberware.Infrastructure.Persistence.Sql;

/// <summary>
/// Design-time factory pre <c>dotnet ef</c> (generovanie migrácií). Pri generovaní sa k databáze
/// **nepripája** — connection string je len placeholder, aby provider zostavil model.
/// V behu aplikácie sa DbContext registruje cez DI (skutočný connection string z konfigurácie).
/// </summary>
public sealed class KyberwareDbContextFactory : IDesignTimeDbContextFactory<KyberwareDbContext>
{
    public KyberwareDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<KyberwareDbContext>()
            .UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=Kyberware;Trusted_Connection=True;")
            .Options;

        return new KyberwareDbContext(options);
    }
}
