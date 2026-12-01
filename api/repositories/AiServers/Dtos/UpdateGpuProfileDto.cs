namespace api.Repositories.AiServers.Dtos;

public class UpdateGpuProfileDto
{
    public List<GpuDto> Gpus { get; set; } = [];
    public long ReservedVramBytes { get; set; }
    public string KvCacheType { get; set; } = "f16";
    public int ParallelRequests { get; set; } = 1;
    public int SafetyMarginPercent { get; set; } = 10;
}
