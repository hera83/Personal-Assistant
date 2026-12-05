namespace web.Services.AssistantApi.Dtos.ReadAloud;

/// <summary>Body til ReadAloud/Preview og ReadAloud/Speak: teksten, der skal prøves (højst 2000 tegn, Markdown er tilladt).</summary>
public class ReadAloudTextRequestDto
{
    public string Text { get; set; } = string.Empty;
}
