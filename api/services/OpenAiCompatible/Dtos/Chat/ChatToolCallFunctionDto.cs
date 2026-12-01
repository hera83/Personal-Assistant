namespace api.Services.OpenAiCompatible.Dtos.Chat;

public class ChatToolCallFunctionDto
{
    public string? Name { get; set; }

    /// <summary>JSON-teksten med argumenterne. I et streamet svar kommer den i stykker.</summary>
    public string? Arguments { get; set; }
}
