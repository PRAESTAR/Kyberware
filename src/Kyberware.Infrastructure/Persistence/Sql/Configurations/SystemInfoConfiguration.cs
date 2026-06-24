using Kyberware.Domain.System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kyberware.Infrastructure.Persistence.Sql.Configurations;

/// <summary>Mapovanie a seed singletonu <see cref="SystemInfo"/> (verzia systému).</summary>
public sealed class SystemInfoConfiguration : IEntityTypeConfiguration<SystemInfo>
{
    public void Configure(EntityTypeBuilder<SystemInfo> builder)
    {
        builder.ToTable("SystemInfo");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.AppVersion).IsRequired().HasMaxLength(50);
        builder.Property(x => x.SchemaVersion).IsRequired().HasMaxLength(50);

        // Seed: singleton verzie pri prvotnej inštalácii (1:1 s aktuálnou verziou systému).
        builder.HasData(new SystemInfo
        {
            Id = 1,
            AppVersion = "1.0.0-alpha",
            SchemaVersion = "1",
            InstalledAtUtc = SeedData.Timestamp,
            UpdatedAtUtc = null,
        });
    }
}
