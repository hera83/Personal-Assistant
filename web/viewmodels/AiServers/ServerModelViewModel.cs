namespace web.ViewModels.AiServers;

public class ServerModelViewModel
{
    public string Name { get; set; } = string.Empty;
    public string? Details { get; set; }
    public string SizeText { get; set; } = string.Empty;
    public string? ContextText { get; set; }
    public List<CapabilityViewModel> Capabilities { get; set; } = [];

    /// <summary>Hverken serveren eller administratoren har oplyst evnerne.</summary>
    public bool CapabilitiesUnknown { get; set; }

    public bool CapabilitiesSetManually { get; set; }
    public bool IsLoaded { get; set; }
    public string? VramText { get; set; }

    /// <summary>Modellens id i appen, når den er aktiveret.</summary>
    public Guid? EnabledModelId { get; set; }

    /// <summary>Der er en operation i kø eller i gang for modellen.</summary>
    public bool Busy { get; set; }
}
