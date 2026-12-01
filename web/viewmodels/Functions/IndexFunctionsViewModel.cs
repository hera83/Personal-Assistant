namespace web.ViewModels.Functions;

public class IndexFunctionsViewModel
{
    public List<FunctionItemViewModel> Tools { get; set; } = [];

    /// <summary>Administratorer kan slå et værktøj fra for alle.</summary>
    public bool IsAdmin { get; set; }

    public string? Message { get; set; }
}
