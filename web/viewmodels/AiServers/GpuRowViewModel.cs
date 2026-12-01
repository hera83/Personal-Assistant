using System.ComponentModel.DataAnnotations;

namespace web.ViewModels.AiServers;

/// <summary>Et grafikkort i formularen. Tomme rækker ignoreres.</summary>
public class GpuRowViewModel
{
    [StringLength(100, ErrorMessage = "Navnet må højst være {1} tegn.")]
    [Display(Name = "Kort")]
    public string? Name { get; set; }

    [Range(0.5, 1024, ErrorMessage = "VRAM skal være mellem {1} og {2} GB.")]
    [Display(Name = "VRAM (GB)")]
    public decimal? VramGb { get; set; }
}
