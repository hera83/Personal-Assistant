namespace web.ViewModels.Documents;

/// <summary>Svaret til js/assistant.js efter en vedhæftning: filen eller fejlen.</summary>
public class AttachResultDocumentsViewModel
{
    public Guid? Id { get; set; }
    public string? Name { get; set; }
    public string? Path { get; set; }
    public string? Error { get; set; }
}
