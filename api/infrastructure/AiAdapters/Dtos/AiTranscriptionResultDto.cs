namespace api.Infrastructure.AiAdapters.Dtos;

public class AiTranscriptionResultDto
{
    /// <summary>Det, der blev sagt. Tom, når der ikke var tale i lyden.</summary>
    public string Text { get; set; } = string.Empty;

    /// <summary>Tiden til at indlæse modellen, hvis serveren oplyser den (fx load_duration).</summary>
    public double? LoadSeconds { get; set; }
}
