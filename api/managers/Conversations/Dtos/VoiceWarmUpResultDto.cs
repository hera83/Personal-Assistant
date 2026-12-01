namespace api.Managers.Conversations.Dtos;

/// <summary>Opvarmningen af tale-rollerne og rollen Samtale, når den håndfri tilstand starter.</summary>
public class VoiceWarmUpResultDto
{
    public WarmUpResultDto SpeechIn { get; set; } = new();
    public WarmUpResultDto SpeechOut { get; set; } = new();
    public WarmUpResultDto Chat { get; set; } = new();
}
