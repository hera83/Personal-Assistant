namespace api.Repositories.Conversations.Dtos;

public class ConversationDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public DateTime? LastMessageAt { get; set; }
    public bool HasExternalContent { get; set; }

    /// <summary>Assistentens navn, da samtalen blev startet. null i samtaler fra før step 10.</summary>
    public string? AssistantName { get; set; }

    /// <summary>Brugerens Soul, da samtalen blev startet. null i samtaler fra før step 10.</summary>
    public string? Soul { get; set; }

    /// <summary>Midlertidig: vises ikke under Samtaler og slettes efter Conversations:TemporaryRetentionHours (step 13).</summary>
    public bool IsTemporary { get; set; }

    /// <summary>Resuméet fra baggrundsjobbet, eller null.</summary>
    public string? Summary { get; set; }
    public DateTime CreatedAt { get; set; }

    /// <summary>Projektet, samtalen hører til (step 18), eller null.</summary>
    public Guid? ProjectId { get; set; }
}
