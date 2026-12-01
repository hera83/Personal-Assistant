namespace web.ViewModels.AiServers;

public class IndexAiServersViewModel
{
    public List<AiServerListItemViewModel> Servers { get; set; } = [];
    public string? Message { get; set; }
    public string? Error { get; set; }
}
