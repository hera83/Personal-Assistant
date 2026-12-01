namespace api.Services.Sglang.Dtos.Server;

/// <summary>GPU-hukommelsen i GB for én DP-rank: vægtene, KV-cachens pulje (SGLang reserverer den ved opstart) og CUDA-grafer pr. fase.</summary>
public class MemoryUsageDto
{
    public double? Weight { get; set; }
    public double? Kvcache { get; set; }
    public Dictionary<string, double>? Graph { get; set; }
}
