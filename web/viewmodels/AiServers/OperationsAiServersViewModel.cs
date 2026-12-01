namespace web.ViewModels.AiServers;

/// <summary>Svaret fra GET /AiServers/Operations/{id} til live-opdateringen af fremdriften.</summary>
public class OperationsAiServersViewModel
{
    public List<OperationViewModel> Operations { get; set; } = [];
    public bool AnyActive { get; set; }
}
