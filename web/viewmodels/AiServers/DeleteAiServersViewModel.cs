namespace web.ViewModels.AiServers;

public class DeleteAiServersViewModel
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string TypeDisplayName { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = string.Empty;
    public string? Error { get; set; }
}
