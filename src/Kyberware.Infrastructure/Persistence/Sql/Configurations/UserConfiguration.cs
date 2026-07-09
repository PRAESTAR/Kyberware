using Kyberware.Domain.Identity;
using Kyberware.Domain.Localization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kyberware.Infrastructure.Persistence.Sql.Configurations;

/// <summary>
/// Mapovanie tabuľky <see cref="User"/> — prvá PII entita (GDPR): bez seedu, záznamy vznikajú
/// JIT provisioningom pri SSO logine. Enumy sa ukladajú ako text (čitateľné pri manuálnej
/// správe dát v DB).
/// </summary>
public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users");
        builder.HasKey(x => x.Id);

        // Identita je kotvená na stabilné Entra object id — presne jeden lokálny záznam na identitu.
        builder.HasIndex(x => x.EntraObjectId).IsUnique();

        builder.Property(x => x.Email).IsRequired().HasMaxLength(320);
        builder.HasIndex(x => x.Email);
        builder.Property(x => x.DisplayName).IsRequired().HasMaxLength(200);

        builder.Property(x => x.Role).HasConversion<string>().IsRequired().HasMaxLength(30);
        builder.Property(x => x.PreferredTheme).HasConversion<string>().IsRequired().HasMaxLength(20);

        // Preferovaný jazyk sa viaže na číselník jazykov; pri odstránení jazyka sa preferencia vynuluje.
        builder.Property(x => x.PreferredLanguage).HasMaxLength(10);
        builder.HasOne<Language>()
            .WithMany()
            .HasForeignKey(x => x.PreferredLanguage)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
