using api.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace api.Data.Configurations;

public class ProjectConfiguration : IEntityTypeConfiguration<Project>
{
    public void Configure(EntityTypeBuilder<Project> builder)
    {
        // NOCASE: et navn bruges kun én gang pr. bruger uden forskel på store og små bogstaver, ligesom projektets mappe.
        builder.Property(x => x.Name).HasMaxLength(200).UseCollation("NOCASE");
        builder.Property(x => x.Description).HasMaxLength(2000);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        builder.HasIndex(x => new { x.UserId, x.Name }).IsUnique();

        // Slettes mappen for altid, mister projektet kun koblingen. Noterne slettes med projektet.
        builder.HasOne(x => x.Folder).WithMany().HasForeignKey(x => x.FolderId).OnDelete(DeleteBehavior.SetNull);

        // Projektbeskrivelsen (step 66): slettes filen for altid, mister projektet kun koblingen.
        builder.HasOne(x => x.BriefFile).WithMany().HasForeignKey(x => x.BriefFileId).OnDelete(DeleteBehavior.SetNull);
        builder.HasMany(x => x.Notes).WithOne().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Cascade);
    }
}
