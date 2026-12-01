namespace web.Services.AssistantApi.Dtos.AiServers;

/// <summary>En servers GPU-profil (GET/PUT AiServers/…GpuProfile/{id}).</summary>
public class GpuProfileDto
{
    public Guid AiServerId { get; set; }
    public string ServerName { get; set; } = string.Empty;
    public List<GpuDto> Gpus { get; set; } = [];
    public long ReservedVramBytes { get; set; }
    public string KvCacheType { get; set; } = "f16";
    public int ParallelRequests { get; set; } = 1;
    public int SafetyMarginPercent { get; set; } = 10;
}
