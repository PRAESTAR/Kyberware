using Kyberware.Domain.Localization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kyberware.Infrastructure.Persistence.Sql.Configurations;

/// <summary>Mapovanie a seed tabuľky <see cref="Language"/> (podporované jazyky).</summary>
public sealed class LanguageConfiguration : IEntityTypeConfiguration<Language>
{
    public void Configure(EntityTypeBuilder<Language> builder)
    {
        builder.ToTable("Languages");
        builder.HasKey(x => x.Code);
        builder.Property(x => x.Code).HasMaxLength(10);
        builder.Property(x => x.NativeName).IsRequired().HasMaxLength(100);
        builder.Property(x => x.EnglishName).IsRequired().HasMaxLength(100);

        // Práve jeden predvolený jazyk (filtrovaný unikátny index).
        builder.HasIndex(x => x.IsDefault).IsUnique().HasFilter("[IsDefault] = 1");

        // Seed: sk (default) + en.
        builder.HasData(
            new Language { Code = "sk", NativeName = "Slovenčina", EnglishName = "Slovak", IsDefault = true, IsActive = true, SortOrder = 0 },
            new Language { Code = "en", NativeName = "English", EnglishName = "English", IsDefault = false, IsActive = true, SortOrder = 1 });
    }
}
