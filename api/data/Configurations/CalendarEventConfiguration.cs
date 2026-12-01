using api.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace api.Data.Configurations;

public class CalendarEventConfiguration : IEntityTypeConfiguration<CalendarEvent>
{
    public void Configure(EntityTypeBuilder<CalendarEvent> builder)
    {
        builder.Property(x => x.Title).HasMaxLength(CalendarEventLimits.MaxTitleChars);
        builder.Property(x => x.Description).HasMaxLength(CalendarEventLimits.MaxDescriptionChars);
        builder.Property(x => x.Location).HasMaxLength(CalendarEventLimits.MaxLocationChars);
        builder.Property(x => x.Recurrence).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.Source).HasConversion<string>().HasMaxLength(20);
        builder.HasIndex(x => new { x.UserId, x.RangeStart });
        // Påmindelserne før aftaler slås op på tværs af brugere.
        builder.HasIndex(x => x.RangeStart);
    }
}
