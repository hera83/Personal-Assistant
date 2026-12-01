using api.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace api.Data.Configurations;

public class MeetingMarkerConfiguration : IEntityTypeConfiguration<MeetingMarker>
{
    public void Configure(EntityTypeBuilder<MeetingMarker> builder)
    {
        builder.Property(x => x.Kind).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.Text).HasMaxLength(500);
        builder.HasIndex(x => x.MeetingId);
    }
}
