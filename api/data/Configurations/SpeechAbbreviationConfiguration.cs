using api.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace api.Data.Configurations;

public class SpeechAbbreviationConfiguration : IEntityTypeConfiguration<SpeechAbbreviation>
{
    public void Configure(EntityTypeBuilder<SpeechAbbreviation> builder)
    {
        // NOCASE: "EU" og "eu" er den samme forkortelse for brugeren.
        builder.Property(x => x.Abbreviation).HasMaxLength(50).UseCollation("NOCASE");
        builder.Property(x => x.Expansion).HasMaxLength(200);
        builder.HasIndex(x => new { x.UserId, x.Abbreviation }).IsUnique();
    }
}
