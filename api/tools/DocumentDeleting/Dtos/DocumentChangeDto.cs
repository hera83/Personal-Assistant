namespace api.Tools.DocumentDeleting.Dtos;

/// <summary>Resultatet af en ændring: stien efter ændringen og en kort besked.</summary>
public class DocumentChangeDto
{
    public string Path { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}
