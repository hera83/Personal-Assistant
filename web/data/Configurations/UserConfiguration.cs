using web.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace web.Data.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        // NOCASE: brugernavne er unikke og slås op uden forskel på store og små bogstaver.
        builder.Property(x => x.UserName).HasMaxLength(100).UseCollation("NOCASE");
        builder.Property(x => x.DisplayName).HasMaxLength(200);
        builder.Property(x => x.PasswordHash).HasMaxLength(500);
        builder.HasIndex(x => x.UserName).IsUnique();

        // Step 20: e-mailen til Glemt adgangskode? er unik, når den er sat (NOCASE som brugernavnet).
        builder.Property(x => x.Email).HasMaxLength(254).UseCollation("NOCASE");
        builder.HasIndex(x => x.Email).IsUnique().HasFilter("\"Email\" IS NOT NULL");
    }
}
