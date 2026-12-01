namespace web.Services.AssistantApi.Dtos.Documents;

/// <summary>Papirkurven. RetentionDays er 0, når den aldrig tømmes automatisk.</summary>
public class DocumentTrashDto
{
    public List<DocumentTrashItemDto> Items { get; set; } = [];
    public int RetentionDays { get; set; }
}
