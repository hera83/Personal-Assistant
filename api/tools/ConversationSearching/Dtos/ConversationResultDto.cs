namespace api.Tools.ConversationSearching.Dtos;

public class ConversationResultDto
{
    /// <summary>Seneste besked, på dansk.</summary>
    public string Date { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;
    public string? Summary { get; set; }

    /// <summary>Uddraget omkring søgeordene, når de står i beskederne.</summary>
    public string? Excerpt { get; set; }
}
