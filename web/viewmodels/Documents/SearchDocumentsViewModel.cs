namespace web.ViewModels.Documents;

/// <summary>Søgning i teksten i dokumenterne.</summary>
public class SearchDocumentsViewModel
{
    public string? Query { get; set; }
    public bool Searched { get; set; }
    public List<SearchHitViewModel> Hits { get; set; } = [];
}
