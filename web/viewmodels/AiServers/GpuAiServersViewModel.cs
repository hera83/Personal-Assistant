using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace web.ViewModels.AiServers;

public class GpuAiServersViewModel
{
    public Guid Id { get; set; }

    public List<GpuRowViewModel> Gpus { get; set; } = [];

    [Range(0, 1024, ErrorMessage = "Det reserverede skal være mellem {1} og {2} GB.")]
    [Display(Name = "Reserveret til andre opgaver (GB)")]
    public decimal ReservedVramGb { get; set; }

    [Display(Name = "KV-cache-type")]
    public string KvCacheType { get; set; } = "f16";

    [Range(1, 16, ErrorMessage = "Samtidige forespørgsler skal være mellem {1} og {2}.")]
    [Display(Name = "Samtidige forespørgsler pr. model")]
    public int ParallelRequests { get; set; } = 1;

    [Range(0, 50, ErrorMessage = "Sikkerhedsmargenen skal være mellem {1} og {2} %.")]
    [Display(Name = "Sikkerhedsmargen (%)")]
    public int SafetyMarginPercent { get; set; } = 10;

    // Kun til visning. Fyldes igen, når formularen vises igen.
    public string ServerName { get; set; } = string.Empty;
    public string TypeDisplayName { get; set; } = string.Empty;
    public ServerStatusViewModel Status { get; set; } = new();
    public List<SelectListItem> KvCacheTypes { get; set; } = [];
    public List<GpuPresetViewModel> Presets { get; set; } = [];
    public string? Message { get; set; }
}
