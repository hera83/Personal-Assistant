namespace api.Infrastructure.AiAdapters.Dtos;

/// <summary>Tale til tekst: én ytring (kapabiliteten SpeechToText).</summary>
public class AiTranscriptionRequestDto
{
    public string Model { get; set; } = string.Empty;

    /// <summary>Ytringen som WAV (16 kHz mono PCM16).</summary>
    public byte[] Wav { get; set; } = [];

    /// <summary>Sproget som ISO 639-1, fx "da".</summary>
    public string Language { get; set; } = "da";

    /// <summary>Instruktionen til modeller, der transskriberer gennem en samtale (fx Ollamas /api/chat med lyden i images).</summary>
    public string Instructions { get; set; } = string.Empty;

    /// <summary>Kontekstvinduet i tokens (Ollama: num_ctx).</summary>
    public int? ContextLength { get; set; }

    /// <summary>Hvor længe modellen bliver i VRAM efter kaldet (Ollama: keep_alive).</summary>
    public string? KeepAlive { get; set; }

    /// <summary>Tænkning til modeller, der kan det. Sættes til false for modeller med evnen thinking, så svaret kun er teksten.</summary>
    public bool? Think { get; set; }
}
