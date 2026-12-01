namespace api.Dtos.AiServers;

/// <summary>En servers GPU-profil i svarene.</summary>
public class GpuProfileItemDto
{
    public Guid AiServerId { get; set; }
    public string ServerName { get; set; } = string.Empty;
    public List<GpuItemDto> Gpus { get; set; } = [];
    public long ReservedVramBytes { get; set; }

    /// <summary>f16, q8_0 eller q4_0.</summary>
    public string KvCacheType { get; set; } = "f16";

    public int ParallelRequests { get; set; }
    public int SafetyMarginPercent { get; set; }
}
