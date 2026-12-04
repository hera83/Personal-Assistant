namespace web.Services.AssistantApi.Dtos.Mail;

/// <summary>En vedhæftning gemt i Dokumenter som Markdown (step 54): stien, originalens endelse (null for en .md) og det, der ikke kom med.</summary>
public class SavedMailAttachmentDto
{
    public Guid FileId { get; set; }
    public string Path { get; set; } = string.Empty;
    public string? ConvertedFrom { get; set; }
    public List<string> Warnings { get; set; } = [];
}
