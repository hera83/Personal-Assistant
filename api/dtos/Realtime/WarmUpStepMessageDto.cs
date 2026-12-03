namespace api.Dtos.Realtime;

/// <summary>Et trin i opvarmningen (protokol 6): hvad der indlæses nu, så siden kan skrive det. Sendes under warmup og voice_start.</summary>
public class WarmUpStepMessageDto
{
    public string Type { get; set; } = RealtimeMessageTypes.WarmUpStep;

    /// <summary>chat, embeddings, prompt, speech_in eller speech_out.</summary>
    public string Step { get; set; } = string.Empty;

    /// <summary>loading, done eller failed.</summary>
    public string State { get; set; } = string.Empty;

    /// <summary>Modellen, trinnet gælder, når det er en model.</summary>
    public string? Model { get; set; }
}
