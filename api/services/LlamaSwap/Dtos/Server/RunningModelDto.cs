namespace api.Services.LlamaSwap.Dtos.Server;

/// <summary>En model i /running. state er starting, ready, stopping eller shutdown.</summary>
public class RunningModelDto
{
    public string Model { get; set; } = string.Empty;
    public string? State { get; set; }
}
