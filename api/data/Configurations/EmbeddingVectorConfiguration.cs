using api.Data.Models;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace api.Data.Configurations;

/// <summary>Det, alle tabeller med embeddings har til fælles (step 25): modellens navn og opslaget pr. bruger og model, som søgningen bruger.</summary>
public static class EmbeddingVectorConfiguration
{
    public const int MaxModelLength = 400;

    public static void Configure<T>(EntityTypeBuilder<T> builder) where T : EmbeddingVector
    {
        builder.Property(x => x.Model).HasMaxLength(MaxModelLength);
        builder.HasIndex(x => new { x.UserId, x.Model });
    }
}
