namespace web.Services.AssistantApi.Dtos.AiServers;

public class UpdateGpuProfileRequestDto
{
    public List<GpuDto> Gpus { get; set; } = [];
    public long ReservedVramBytes { get; set; }
    public string KvCacheType { get; set; } = "f16";
    public int ParallelRequests { get; set; } = 1;
    public int SafetyMarginPercent { get; set; } = 10;
}
