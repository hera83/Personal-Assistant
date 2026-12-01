namespace web.Services.AssistantApi.Dtos.ModelRoles;

/// <summary>Én type tekster (Memory, Conversations, Documents eller Mails) med antallet, der har en embedding, og i alt.</summary>
public class EmbeddingTypeStatusDto
{
    public string Type { get; set; } = string.Empty;
    public int Done { get; set; }
    public int Total { get; set; }
}
