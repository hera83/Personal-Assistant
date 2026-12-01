using api.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace api.Data.Configurations;

public class UserSettingConfiguration : IEntityTypeConfiguration<UserSetting>
{
    public void Configure(EntityTypeBuilder<UserSetting> builder)
    {
        builder.Property(x => x.AssistantName).HasMaxLength(50);
        builder.Property(x => x.WakeWord).HasMaxLength(50);
        builder.Property(x => x.Soul).HasMaxLength(8000);
        builder.Property(x => x.Theme).HasConversion<string>().HasMaxLength(10);
        builder.Property(x => x.Voice).HasMaxLength(300);
        builder.Property(x => x.SpeechRate).HasDefaultValue(1.0);
        builder.Property(x => x.RetranscribeMode).HasConversion<string>().HasMaxLength(10).HasDefaultValue(RetranscribeMode.Always);
        // Standarden 2 for eksisterende rækker. 0 (slået fra) er et gyldigt valg, så EF skal altid sende værdien: sentinel -1 i stedet for 0.
        builder.Property(x => x.LiveSuggestionMinutes).HasDefaultValue(2).HasSentinel(-1);
        builder.HasIndex(x => x.UserId).IsUnique();
    }
}
