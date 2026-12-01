using System.ComponentModel.DataAnnotations;

namespace api.Dtos.AiServers;

public class UpdateGpuProfileAiServersRequestDto
{
    [MaxLength(16, ErrorMessage = "Højst {1} GPU'er.")]
    public List<GpuItemDto> Gpus { get; set; } = [];

    /// <summary>VRAM, som andre opgaver bruger på GPU'erne.</summary>
    [Range(0, long.MaxValue, ErrorMessage = "Det reserverede kan ikke være negativt.")]
    public long ReservedVramBytes { get; set; }

    [AllowedValues("f16", "q8_0", "q4_0", ErrorMessage = "KV-cache-typen skal være f16, q8_0 eller q4_0.")]
    public string KvCacheType { get; set; } = "f16";

    [Range(1, 16, ErrorMessage = "Samtidige forespørgsler skal være mellem {1} og {2}.")]
    public int ParallelRequests { get; set; } = 1;

    [Range(0, 50, ErrorMessage = "Sikkerhedsmargenen skal være mellem {1} og {2} %.")]
    public int SafetyMarginPercent { get; set; } = 10;
}
