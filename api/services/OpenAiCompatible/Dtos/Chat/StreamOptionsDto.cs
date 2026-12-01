namespace api.Services.OpenAiCompatible.Dtos.Chat;

public class StreamOptionsDto
{
    /// <summary>Beder serveren sende antal tokens i det sidste stykke.</summary>
    public bool IncludeUsage { get; set; } = true;
}
