namespace web.ViewModels.Documents;

/// <summary>
/// Svaret til js/assistant.js efter en vedhæftning: filen eller fejlen. Er filen lavet om til Markdown (step 54), siger Message det,
/// fx "Rapport.docx er lavet til Markdown og gemt som Rapport.md. 2 billeder kom ikke med."
/// </summary>
public class AttachResultDocumentsViewModel
{
    public Guid? Id { get; set; }
    public string? Name { get; set; }
    public string? Path { get; set; }
    public string? ConvertedFrom { get; set; }
    public List<string> Warnings { get; set; } = [];
    public string? Message { get; set; }
    public string? Error { get; set; }
}
