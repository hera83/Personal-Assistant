namespace api.Services.Mcp.Dtos.Tools;

/// <summary>Resultatet af et kald som tekst. IsError betyder, at værktøjet selv meldte en fejl (isError), fx ugyldige argumenter.</summary>
public sealed class CallToolResponseDto
{
    public bool IsError { get; set; }

    /// <summary>Tekstindholdet. Billeder og lyd er erstattet af en kort besked.</summary>
    public string Text { get; set; } = string.Empty;
}
