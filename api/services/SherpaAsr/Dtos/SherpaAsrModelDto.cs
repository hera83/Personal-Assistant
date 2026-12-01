namespace api.Services.SherpaAsr.Dtos;

/// <summary>En hentet model til talegenkendelse i app_files/SpeechModels/.</summary>
public class SherpaAsrModelDto
{
    public string Name { get; set; } = string.Empty;

    /// <summary>whisper, transducer, qwen3 eller ctc (<see cref="SherpaAsrKind"/>).</summary>
    public string Kind { get; set; } = string.Empty;

    /// <summary>Mappens samlede størrelse.</summary>
    public long SizeBytes { get; set; }

    /// <summary>int8, hvis modellens filer er kvantiseret, ellers float32.</summary>
    public string Quantization { get; set; } = string.Empty;

    public DateTime UpdatedAt { get; set; }
}
