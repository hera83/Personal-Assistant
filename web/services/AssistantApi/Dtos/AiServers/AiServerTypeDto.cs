namespace web.Services.AssistantApi.Dtos.AiServers;

/// <summary>En servertype, som api har en adapter til (GET AiServers/GetTypes).</summary>
public class AiServerTypeDto
{
    public string ServerType { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public List<string> Capabilities { get; set; } = [];

    /// <summary>Falsk for en server, der er bygget ind i api og ingen adresse har (Piper).</summary>
    public bool RequiresAddress { get; set; } = true;
}
