namespace web.ViewModels.Documents;

/// <summary>En mappe i valglisten, når noget flyttes. Disabled for mappen selv og dens undermapper.</summary>
public class FolderOptionViewModel
{
    public Guid Id { get; set; }
    public string Path { get; set; } = string.Empty;
    public bool Disabled { get; set; }
}
