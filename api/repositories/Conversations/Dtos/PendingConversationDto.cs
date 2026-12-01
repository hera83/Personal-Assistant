namespace api.Repositories.Conversations.Dtos;

/// <summary>En samtale, der har stået stille og venter på resumé og forslag til hukommelse (baggrundsjobbet, på tværs af brugere).</summary>
public class PendingConversationDto
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public bool IsTemporary { get; set; }
    public DateTime LastMessageAt { get; set; }

    /// <summary>Seneste besked, da samtalen sidst blev behandlet, eller null. Forslag laves kun ud fra beskederne efter.</summary>
    public DateTime? ProcessedAt { get; set; }
}
