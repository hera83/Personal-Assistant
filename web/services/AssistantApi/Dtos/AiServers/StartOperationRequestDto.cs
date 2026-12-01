namespace web.Services.AssistantApi.Dtos.AiServers;

public class StartOperationRequestDto
{
    /// <summary>Download, Update eller Delete.</summary>
    public string Kind { get; set; } = string.Empty;

    public string ModelName { get; set; } = string.Empty;
    public string? ConfirmModelName { get; set; }
}
