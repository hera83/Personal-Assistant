using System.ComponentModel.DataAnnotations;

namespace api.Dtos.AiServers;

public class UpdateEnabledModelAiServersRequestDto
{
    /// <summary>Hent evnerne fra serveren igen i stedet for at bruge Capabilities.</summary>
    public bool UseServerCapabilities { get; set; }

    /// <summary>Evner sat i hånden: completion, tools, vision, audio, speech, thinking, embedding.</summary>
    public List<string> Capabilities { get; set; } = [];

    /// <summary>VRAM-forbrug sat i hånden, når serveren ikke kan oplyse det. Tom = ukendt.</summary>
    [Range(0, long.MaxValue, ErrorMessage = "VRAM-forbruget kan ikke være negativt.")]
    public long? ManualVramBytes { get; set; }

    /// <summary>KV-cache pr. token i bytes, når modellens metadata mangler. Tom = ukendt.</summary>
    [Range(0, long.MaxValue, ErrorMessage = "KV pr. token kan ikke være negativt.")]
    public long? ManualKvBytesPerToken { get; set; }
}
