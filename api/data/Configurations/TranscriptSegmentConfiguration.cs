using api.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace api.Data.Configurations;

public class TranscriptSegmentConfiguration : IEntityTypeConfiguration<TranscriptSegment>
{
    public void Configure(EntityTypeBuilder<TranscriptSegment> builder)
    {
        builder.Property(x => x.Text).HasMaxLength(4000);
        builder.Property(x => x.Speaker).HasConversion<string>().HasMaxLength(20);
        builder.HasIndex(x => new { x.MeetingId, x.StartMs });
        builder.HasIndex(x => x.UserId);
        builder.HasOne<Meeting>().WithMany().HasForeignKey(x => x.MeetingId).OnDelete(DeleteBehavior.Cascade);
    }
}
