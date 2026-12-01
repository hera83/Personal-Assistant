using System.ComponentModel.DataAnnotations;

namespace web.ViewModels.AiServers;

public class ModelsAiServersViewModel
{
    public Guid ServerId { get; set; }
    public string ServerName { get; set; } = string.Empty;
    public string TypeDisplayName { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = string.Empty;
    public ServerStatusViewModel Status { get; set; } = new();

    /// <summary>Tillad modeladministration er slået til på serveren.</summary>
    public bool AllowModelManagement { get; set; }

    public bool CanPull { get; set; }
    public bool CanUpdate { get; set; }
    public bool CanDelete { get; set; }
    public bool CanUnload { get; set; }
    public bool LoadedModelsKnown { get; set; }

    /// <summary>Serveren svarer ikke. Så vises kun de aktiverede modeller.</summary>
    public string? Unavailable { get; set; }

    public List<ServerModelViewModel> Models { get; set; } = [];

    /// <summary>Aktiverede modeller, som serveren ikke har (eller alle aktiverede, når serveren ikke svarer).</summary>
    public List<EnabledModelViewModel> OtherEnabledModels { get; set; } = [];

    public List<OperationViewModel> Operations { get; set; } = [];
    public bool AnyActiveOperation { get; set; }

    [Display(Name = "Model")]
    public string? DownloadModelName { get; set; }

    /// <summary>Eksemplet i feltet til download. Servertyperne skriver modelnavnet forskelligt.</summary>
    public string DownloadPlaceholder { get; set; } = string.Empty;

    /// <summary>Hvor navnet findes, og om der vises fremdrift.</summary>
    public string DownloadHint { get; set; } = string.Empty;

    public string? Message { get; set; }
    public string? Error { get; set; }
}
