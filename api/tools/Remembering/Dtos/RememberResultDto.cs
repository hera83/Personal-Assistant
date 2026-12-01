namespace api.Tools.Remembering.Dtos;

/// <summary>Resultatet af Husk til modellen.</summary>
public class RememberResultDto
{
    /// <summary>saved, suggested, already_known eller already_suggested.</summary>
    public string Status { get; set; } = string.Empty;

    public string Category { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}
