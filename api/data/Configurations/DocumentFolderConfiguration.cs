using api.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace api.Data.Configurations;

public class DocumentFolderConfiguration : IEntityTypeConfiguration<DocumentFolder>
{
    public void Configure(EntityTypeBuilder<DocumentFolder> builder)
    {
        // NOCASE: navne er unikke i en mappe uden forskel på store og små bogstaver (for a-z, resten tjekker DocumentManager).
        builder.Property(x => x.Name).HasMaxLength(200).UseCollation("NOCASE");
        builder.Property(x => x.Root).HasConversion<string>().HasMaxLength(20);
        builder.HasOne(x => x.Parent).WithMany().HasForeignKey(x => x.ParentId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(x => new { x.ParentId, x.Name }).IsUnique().HasFilter("\"DeletedAt\" IS NULL");
        builder.HasIndex(x => new { x.UserId, x.Root }).IsUnique().HasFilter("\"ParentId\" IS NULL");
        builder.HasIndex(x => new { x.UserId, x.TrashedWithId });
    }
}
