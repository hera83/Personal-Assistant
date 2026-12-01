namespace api.Services.OpenAiCompatible.Dtos.Chat;

/// <summary>
/// Udvidelse i llama.cpp (og servere bygget på den): tider for svaret i det sidste stykke af strømmen.
/// predicted er svaret, prompt er den del af prompten, der ikke lå i cachen.
/// </summary>
public class TimingsDto
{
    public double? PromptMs { get; set; }
    public int? PromptN { get; set; }
    public double? PredictedMs { get; set; }
    public int? PredictedN { get; set; }
}
