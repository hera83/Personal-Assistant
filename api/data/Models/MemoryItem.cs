namespace api.Data.Models;

/// <summary>
/// Noget, assistenten husker om brugeren (step 13): en kort tekst i en kategori. Et forslag (udtrukket af en samtale, eller Husk efter
/// indhold udefra) bruges først, når brugeren har godkendt det.
/// </summary>
public class MemoryItem : EntityBase
{
    public Guid UserId { get; set; }
    public MemoryCategory Category { get; set; } = MemoryCategory.Other;
    public string Text { get; set; } = string.Empty;
    public MemoryStatus Status { get; set; } = MemoryStatus.Approved;
    public MemorySource Source { get; set; } = MemorySource.User;

    /// <summary>Samtalen, hukommelsen kom fra. Sættes til null, når samtalen slettes.</summary>
    public Guid? SourceConversationId { get; set; }
    public Conversation? SourceConversation { get; set; }
}
