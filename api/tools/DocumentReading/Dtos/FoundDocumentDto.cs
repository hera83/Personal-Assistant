namespace api.Tools.DocumentReading.Dtos;

/// <summary>Et dokument fra find_document: stien, navnet og hvor godt det passer (exact, sure eller similar).</summary>
public class FoundDocumentDto
{
    public string Path { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Match { get; set; } = string.Empty;
}
