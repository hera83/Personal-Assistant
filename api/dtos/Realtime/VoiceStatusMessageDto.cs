namespace api.Dtos.Realtime;

/// <summary>Svar på voice_start: om tale ind, tale ud og samtalen er klar til den håndfri tilstand.</summary>
public class VoiceStatusMessageDto
{
    public string Type { get; set; } = RealtimeMessageTypes.VoiceStatus;
    public VoiceRoleStatusDto SpeechIn { get; set; } = new();
    public VoiceRoleStatusDto SpeechOut { get; set; } = new();
    public VoiceRoleStatusDto Chat { get; set; } = new();
}
