using System.ComponentModel.DataAnnotations;

namespace web.ViewModels.AiServers;

public class EditModelAiServersViewModel
{
    public Guid Id { get; set; }
    public Guid ServerId { get; set; }
    public string ServerName { get; set; } = string.Empty;
    public string ModelName { get; set; } = string.Empty;

    /// <summary>Kan serveren selv oplyse modellens evner?</summary>
    public bool ServerProvidesCapabilities { get; set; }

    [Display(Name = "Brug serverens oplysninger om evnerne")]
    public bool UseServerCapabilities { get; set; }

    public List<string> SelectedCapabilities { get; set; } = [];

    [Range(0.01, 1000, ErrorMessage = "VRAM-forbruget skal være mellem {1} og {2} GB.")]
    [Display(Name = "VRAM-forbrug i GB (valgfrit)")]
    public decimal? ManualVramGb { get; set; }

    [Range(0.01, 100_000, ErrorMessage = "KV pr. token skal være mellem {1} og {2} KB.")]
    [Display(Name = "KV-cache pr. token i KB (valgfrit)")]
    public decimal? ManualKvKbPerToken { get; set; }

    // Kun til visning.
    public List<CapabilityOptionViewModel> Options { get; set; } = [];

    /// <summary>Serveren har oplyst KV-cachens opbygning, så felterne til VRAM og KV ikke er nødvendige.</summary>
    public bool HasKvLayout { get; set; }

    /// <summary>Senest målte VRAM, fx "8,08 GB ved 32k tokens (25. nov. 2026 10.15)".</summary>
    public string? MeasuredText { get; set; }
    public string? Message { get; set; }
}
