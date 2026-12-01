namespace web.ViewModels.Documents;

/// <summary>Filens tidligere versioner, nyeste først.</summary>
public class VersionsDocumentsViewModel
{
    public Guid FileId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
    public int CurrentVersion { get; set; }
    public string CurrentUpdatedText { get; set; } = string.Empty;
    public bool IsText { get; set; }
    public List<VersionRowViewModel> Versions { get; set; } = [];
}
