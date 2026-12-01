using System.ComponentModel.DataAnnotations;

namespace web.ViewModels.McpServers;

/// <summary>Et værktøj på fanen Værktøjer. Id, IsEnabled og IsReadOnly sendes med formularen.</summary>
public class McpToolItemViewModel
{
    public Guid Id { get; set; }

    [Display(Name = "Aktiveret")]
    public bool IsEnabled { get; set; }

    [Display(Name = "Kun læsning")]
    public bool IsReadOnly { get; set; }

    public string Name { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    /// <summary>Argumenterne fra skemaet, fx "room (påkrævet)".</summary>
    public string? ParametersText { get; set; }

    public bool ReadOnlyHint { get; set; }
    public bool IsAvailable { get; set; }
    public bool ChangedByServer { get; set; }
}
