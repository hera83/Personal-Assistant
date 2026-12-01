namespace api.Services.LlamaSwap.Dtos.Server;

/// <summary>GET /running: de processer, der ikke er stoppet.</summary>
public class RunningResponseDto
{
    public List<RunningModelDto>? Running { get; set; }
}
