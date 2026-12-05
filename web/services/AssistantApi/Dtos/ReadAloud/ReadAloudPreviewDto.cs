namespace web.Services.AssistantApi.Dtos.ReadAloud;

/// <summary>Svaret fra ReadAloud/Preview: teksten delt i sætninger, som den står, og som stemmen siger den.</summary>
public class ReadAloudPreviewDto
{
    public List<ReadAloudPreviewSentenceDto> Sentences { get; set; } = [];
}
