namespace api.Data.Models;

/// <summary>
/// En embedding (step 25): vektoren for en tekst i appen, beregnet med rollen Embeddings. Hver type har sin egen tabel med en fremmednøgle til
/// rækken, teksten kommer fra, så vektoren slettes med rækken (DocumentChunkEmbedding, MemoryItemEmbedding, ConversationEmbedding,
/// MailMessageEmbedding og fra step 76 PersonFactEmbedding). Model er serverens id og modellens navn (managers/Embeddings/EmbeddingQuery.ModelKey), så alt beregnes igen, når rollen
/// skifter model.
/// </summary>
public abstract class EmbeddingVector : EntityBase
{
    public Guid UserId { get; set; }

    /// <summary>Serverens id og modellens navn, fx "0195…/embeddinggemma:300m".</summary>
    public string Model { get; set; } = string.Empty;

    /// <summary>Den normaliserede vektor som float32 i little endian (extensions/VectorMath). Tom: teksten kunne ikke beregnes og prøves igen med en ny model.</summary>
    public byte[] Vector { get; set; } = [];
}
