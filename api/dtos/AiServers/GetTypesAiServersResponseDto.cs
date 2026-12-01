namespace api.Dtos.AiServers;

public class GetTypesAiServersResponseDto
{
    public string ServerType { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public List<string> Capabilities { get; set; } = [];

    /// <summary>false for en indbygget server uden adresse (Piper i api). Så skal feltet Adresse ikke udfyldes.</summary>
    public bool RequiresAddress { get; set; } = true;
}
