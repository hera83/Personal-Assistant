using api.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace api.Data.Configurations;

public class MeetingConfiguration : IEntityTypeConfiguration<Meeting>
{
    public void Configure(EntityTypeBuilder<Meeting> builder)
    {
        builder.Property(x => x.Title).HasMaxLength(200);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.RecordingPath).HasMaxLength(300);
        builder.Property(x => x.RetranscriptionStatus).HasConversion<string>().HasMaxLength(20).HasDefaultValue(RetranscriptionStatus.None);
        builder.Property(x => x.RetranscriptionError).HasMaxLength(1000);
        builder.HasIndex(x => x.RetranscriptionStatus);
        builder.HasIndex(x => new { x.UserId, x.StartedAt });
        builder.HasIndex(x => x.Status);
        builder.HasIndex(x => new { x.UserId, x.ProjectId });

        // Mappen og filerne kan slettes for altid i dokumenterne uden at slette mødet.
        builder.HasOne(x => x.Folder).WithMany().HasForeignKey(x => x.FolderId).OnDelete(DeleteBehavior.SetNull);

        // Slettes projektet, bliver mødet uden projekt (step 18).
        builder.HasOne<Project>().WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(x => x.AudioFile).WithMany().HasForeignKey(x => x.AudioFileId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(x => x.TranscriptFile).WithMany().HasForeignKey(x => x.TranscriptFileId).OnDelete(DeleteBehavior.SetNull);

        builder.HasMany(x => x.Participants).WithOne().HasForeignKey(x => x.MeetingId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(x => x.Notes).WithOne().HasForeignKey(x => x.MeetingId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(x => x.Markers).WithOne().HasForeignKey(x => x.MeetingId).OnDelete(DeleteBehavior.Cascade);
    }
}
