namespace web.ViewModels.AiServers;

public class EnabledModelViewModel
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public List<CapabilityViewModel> Capabilities { get; set; } = [];
    public string? ContextText { get; set; }
}
