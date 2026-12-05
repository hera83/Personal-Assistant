using api.Repositories.DocumentFiles.Dtos;

namespace api.Managers.Documents.Dtos;

/// <summary>Et stykke af en tekstfil til værktøjet Læs fil: teksten fra Offset og hvor meget, der er i alt.</summary>
public class DocumentTextSegmentDto
{
    public DocumentFileDto File { get; set; } = new();
    public string Path { get; set; } = string.Empty;

    /// <summary>Det, der blev bedt om, når filen blev fundet, fordi navnet ligner (step 62). null, når stien eller navnet passede.</summary>
    public string? MatchedFrom { get; set; }
    public string Text { get; set; } = string.Empty;
    public int Offset { get; set; }
    public int TotalChars { get; set; }
    public bool HasMore => Offset + Text.Length < TotalChars;
}
