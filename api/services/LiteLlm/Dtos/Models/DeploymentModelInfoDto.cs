namespace api.Services.LiteLlm.Dtos.Models;

/// <summary>
/// model_info: LiteLLM's kendte modeller (omkostningskortet) flettet med det, administratoren har skrevet i konfigurationen.
/// For egne modeller er felterne null, medmindre de er sat i konfigurationen.
/// </summary>
public class DeploymentModelInfoDto
{
    /// <summary>Kontekstvinduet. LiteLLM skriver det somme tider som decimaltal (16385.0).</summary>
    public double? MaxInputTokens { get; set; }

    /// <summary>chat, completion, embedding, image_generation, audio_transcription, audio_speech …</summary>
    public string? Mode { get; set; }

    public bool? SupportsFunctionCalling { get; set; }
    public bool? SupportsVision { get; set; }
    public bool? SupportsReasoning { get; set; }
    public bool? SupportsAudioInput { get; set; }
}
