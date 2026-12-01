using api.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace api.Data.Configurations;

public class TaskItemConfiguration : IEntityTypeConfiguration<TaskItem>
{
    public void Configure(EntityTypeBuilder<TaskItem> builder)
    {
        builder.Property(x => x.Title).HasMaxLength(1000);
        builder.Property(x => x.Assignee).HasMaxLength(200);
        builder.Property(x => x.Origin).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.LiveStatus).HasConversion<string>().HasMaxLength(20);
        builder.HasIndex(x => new { x.UserId, x.MeetingId });

        // Mødets opgaver slettes med mødet. Opgaverne fra et referat mister kun koblingen, hvis referatet forsvinder.
        builder.HasOne<Meeting>().WithMany().HasForeignKey(x => x.MeetingId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<MeetingReport>().WithMany().HasForeignKey(x => x.MeetingReportId).OnDelete(DeleteBehavior.SetNull);

        // Opgaver, der er oprettet i et projekt, slettes med projektet (step 18).
        builder.HasIndex(x => new { x.UserId, x.ProjectId });
        builder.HasOne<Project>().WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Cascade);
    }
}
