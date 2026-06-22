using Microsoft.EntityFrameworkCore;

namespace Kyberware.Infrastructure.Persistence.Sql;

/// <summary>
/// Hlavný EF Core DbContext nad MS SQL Serverom.
/// Tabuľky pridávame ako <see cref="DbSet{T}"/> properties.
/// </summary>
public class KyberwareDbContext : DbContext
{
    public KyberwareDbContext(DbContextOptions<KyberwareDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Aplikuje všetky IEntityTypeConfiguration<T> z assembly Infrastructure.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(KyberwareDbContext).Assembly);
    }
}
