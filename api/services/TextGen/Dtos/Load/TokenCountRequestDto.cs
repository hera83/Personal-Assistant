namespace api.Services.TextGen.Dtos.Load;

/// <summary>POST /v1/internal/token-count. Bruges kun til at se, om en model er indlæst og klar.</summary>
public class TokenCountRequestDto
{
    public string Text { get; set; } = string.Empty;
}
