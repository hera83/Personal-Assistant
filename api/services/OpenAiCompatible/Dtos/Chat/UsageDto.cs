namespace api.Services.OpenAiCompatible.Dtos.Chat;

public class UsageDto
{
    public int? PromptTokens { get; set; }
    public int? CompletionTokens { get; set; }
}
