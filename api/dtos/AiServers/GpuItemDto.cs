using System.ComponentModel.DataAnnotations;

namespace api.Dtos.AiServers;

/// <summary>Et grafikkort.</summary>
public class GpuItemDto
{
    [Required(ErrorMessage = "Skriv kortets navn.")]
    [StringLength(100, ErrorMessage = "Navnet må højst være {1} tegn.")]
    public string Name { get; set; } = string.Empty;

    [Range(1, long.MaxValue, ErrorMessage = "VRAM skal være større end 0.")]
    public long VramBytes { get; set; }
}
