namespace api.Services.OpenAiCompatible.Dtos.Chat;

public class ContentPartDto
{
    /// <summary>"text" eller "image_url".</summary>
    public string Type { get; set; } = string.Empty;

    public string? Text { get; set; }
    public ImageUrlDto? ImageUrl { get; set; }
}
