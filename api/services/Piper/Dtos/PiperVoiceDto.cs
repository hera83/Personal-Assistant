namespace api.Services.Piper.Dtos;

/// <summary>En Piper-stemme, der er hentet til app_files/Voices/.</summary>
public class PiperVoiceDto
{
    /// <summary>Stemmens navn som hos Piper, fx da_DK-talesyntese-medium.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Alle stemmens filer tilsammen.</summary>
    public long SizeBytes { get; set; }

    /// <summary>Størrelsen af modellen (.onnx), som er det, der fylder i RAM, når stemmen er indlæst.</summary>
    public long ModelBytes { get; set; }

    public DateTime UpdatedAt { get; set; }
}
