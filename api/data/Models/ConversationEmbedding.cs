namespace api.Data.Models;

/// <summary>
/// Embeddingen af en samtales titel og resumé (step 25). Ejes af repositories/Conversations/, slettes med samtalen og beregnes igen, når
/// baggrundsjobbet giver samtalen et nyt resumé.
/// </summary>
public class ConversationEmbedding : EmbeddingVector
{
    public Guid ConversationId { get; set; }
    public Conversation? Conversation { get; set; }
}
