using Kyberware.Domain.System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kyberware.Infrastructure.Persistence.Sql.Configurations;

/// <summary>Mapovanie a seed tabuľky <see cref="Setting"/> (DB-driven konfigurácia, key/value).</summary>
public sealed class SettingConfiguration : IEntityTypeConfiguration<Setting>
{
    public void Configure(EntityTypeBuilder<Setting> builder)
    {
        builder.ToTable("Settings");
        builder.HasKey(x => x.Key);
        builder.Property(x => x.Key).HasMaxLength(128);
        builder.Property(x => x.Category).IsRequired().HasMaxLength(64);
        builder.HasIndex(x => x.Category);

        // Seed: defaulty 1:1 s konfiguráciou (kyberware.json). GA4 je tu aj v JSON — DB je riadiaca,
        // JSON seed/fallback. MeasurementId prázdny, GA4 vypnuté (privacy by default).
        builder.HasData(
            new Setting { Key = "Application:Name", Value = "Kyberware", Category = "Application", UpdatedAtUtc = SeedData.Timestamp },
            new Setting { Key = "Localization:DefaultLanguage", Value = "sk", Category = "Localization", UpdatedAtUtc = SeedData.Timestamp },
            new Setting { Key = "Analytics:Ga4:Enabled", Value = "false", Category = "Analytics", UpdatedAtUtc = SeedData.Timestamp },
            new Setting { Key = "Analytics:Ga4:MeasurementId", Value = string.Empty, Category = "Analytics", UpdatedAtUtc = SeedData.Timestamp });
    }
}
