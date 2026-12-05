namespace web.Services.AssistantApi.Dtos.ReadAloud;

public class ReadAloudPreviewSentenceDto
{
    public string Text { get; set; } = string.Empty;
    public string Spoken { get; set; } = string.Empty;
    public bool IsHeading { get; set; }
}
