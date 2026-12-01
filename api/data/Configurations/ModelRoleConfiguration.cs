using api.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace api.Data.Configurations;

public class ModelRoleConfiguration : IEntityTypeConfiguration<ModelRole>
{
    public void Configure(EntityTypeBuilder<ModelRole> builder)
    {
        builder.Property(x => x.Role).HasMaxLength(50);
        builder.Property(x => x.KeepAlive).HasMaxLength(20);
        builder.HasIndex(x => x.Role).IsUnique();

        // En model, der bruges i en rolle, kan ikke deaktiveres (slettes). Det tjekkes i managers/AiServers/, og databasen forhindrer det også.
        builder.HasOne(x => x.AiServerModel).WithMany().HasForeignKey(x => x.AiServerModelId).OnDelete(DeleteBehavior.Restrict);
    }
}
