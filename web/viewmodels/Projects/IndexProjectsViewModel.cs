namespace web.ViewModels.Projects;

/// <summary>Siden Projekter: projekterne som kort, aktive først.</summary>
public class IndexProjectsViewModel
{
    public List<ProjectCardViewModel> Items { get; set; } = [];
    public string? Message { get; set; }
    public string? Error { get; set; }
}
