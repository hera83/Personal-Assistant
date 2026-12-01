namespace web.ViewModels.AiServers;

/// <summary>Fanerne Server og Modeller på en AI-servers sider (views/AiServers/_ServerTabs.cshtml).</summary>
public class ServerTabsViewModel
{
    public Guid ServerId { get; set; }

    /// <summary>Models, Gpu eller Edit.</summary>
    public string Active { get; set; } = string.Empty;
}
