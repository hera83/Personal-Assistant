namespace api.Managers.AiServers.Dtos;

/// <summary>Serverens indstillinger, der påvirker VRAM (fra GPU-profilen).</summary>
public class VramSettingsDto
{
    public string KvCacheType { get; set; } = "f16";
    public int ParallelRequests { get; set; } = 1;
}
