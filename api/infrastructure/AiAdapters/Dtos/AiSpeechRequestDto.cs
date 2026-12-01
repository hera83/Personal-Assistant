namespace api.Infrastructure.AiAdapters.Dtos;

/// <summary>Tekst til tale: én sætning (kapabiliteten TextToSpeech).</summary>
public class AiSpeechRequestDto
{
    /// <summary>Stemmen (modellen) på serveren, fx en Piper-stemme.</summary>
    public string Model { get; set; } = string.Empty;

    public string Text { get; set; } = string.Empty;

    /// <summary>Taleren i stemmer med flere talere. null = stemmens første.</summary>
    public int? Speaker { get; set; }

    /// <summary>Hastigheden, hvor 1 er normal. null = 1.</summary>
    public double? Speed { get; set; }
}
