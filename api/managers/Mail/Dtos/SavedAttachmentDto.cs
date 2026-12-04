namespace api.Managers.Mail.Dtos;

/// <summary>
/// En vedhæftning, der er gemt i Dokumenter som Markdown (step 54): filens id og stien, fx "Dokumenthotel/Mail/Tilbud.md", endelsen på
/// originalen (null for en .md) og advarslerne fra konverteringen.
/// </summary>
public class SavedAttachmentDto
{
    public Guid FileId { get; set; }
    public string Path { get; set; } = string.Empty;
    public string? ConvertedFrom { get; set; }
    public List<string> Warnings { get; set; } = [];
}
