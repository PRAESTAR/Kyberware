using Kyberware.Domain.Identity;
using Kyberware.Domain.Localization;
using Kyberware.Domain.System;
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

    /// <summary>Metadáta inštalácie / verzia systému (singleton).</summary>
    public DbSet<SystemInfo> SystemInfo => Set<SystemInfo>();

    /// <summary>DB-driven konfigurácia (key/value).</summary>
    public DbSet<Setting> Settings => Set<Setting>();

    /// <summary>Podporované jazyky.</summary>
    public DbSet<Language> Languages => Set<Language>();

    /// <summary>Generické preklady UI textov.</summary>
    public DbSet<LocalizedText> LocalizedTexts => Set<LocalizedText>();

    /// <summary>Používatelia (PII — GDPR); vznikajú JIT provisioningom pri SSO logine.</summary>
    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Aplikuje všetky IEntityTypeConfiguration<T> z assembly Infrastructure.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(KyberwareDbContext).Assembly);
    }
}
