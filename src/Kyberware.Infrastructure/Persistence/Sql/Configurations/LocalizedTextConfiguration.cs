using Kyberware.Domain.Localization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kyberware.Infrastructure.Persistence.Sql.Configurations;

/// <summary>Mapovanie a seed tabuľky <see cref="LocalizedText"/> (generické preklady UI textov).</summary>
public sealed class LocalizedTextConfiguration : IEntityTypeConfiguration<LocalizedText>
{
    public void Configure(EntityTypeBuilder<LocalizedText> builder)
    {
        builder.ToTable("LocalizedTexts");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ResourceKey).IsRequired().HasMaxLength(256);
        builder.Property(x => x.LanguageCode).IsRequired().HasMaxLength(10);
        builder.Property(x => x.Value).IsRequired();

        // Jeden preklad na (ResourceKey, jazyk).
        builder.HasIndex(x => new { x.ResourceKey, x.LanguageCode }).IsUnique();

        // FK na Language.Code (bez navigácie); zákaz zmazať jazyk s prekladmi.
        builder.HasOne<Language>()
            .WithMany()
            .HasForeignKey(x => x.LanguageCode)
            .HasPrincipalKey(x => x.Code)
            .OnDelete(DeleteBehavior.Restrict);

        // Seed: názov aplikácie v oboch jazykoch (1:1 demonštrácia multi-jazyčného mechanizmu).
        builder.HasData(
            new LocalizedText { Id = 1, ResourceKey = "App.Title", LanguageCode = "sk", Value = "Kyberware" },
            new LocalizedText { Id = 2, ResourceKey = "App.Title", LanguageCode = "en", Value = "Kyberware" });
    }
}
