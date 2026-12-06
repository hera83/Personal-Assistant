namespace api.Repositories.Conversations.Dtos;

/// <summary>En samtale, der passer til en søgning: det bedste uddrag fra beskederne (eller resuméet) og bm25 (lavere er bedre).</summary>
public class ConversationHitDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Summary { get; set; }
    public DateTime LastMessageAt { get; set; }
    public string? Excerpt { get; set; }

    /// <summary>Har samtalen fået indhold udefra? Så kommer den ikke af sig selv med i prompten i en ny samtale (tools.md regel 11).</summary>
    public bool HasExternalContent { get; set; }
    public double Score { get; set; }

    /// <summary>Projektet, samtalen hører til (step 67), eller null.</summary>
    public Guid? ProjectId { get; set; }

    public string? ProjectName { get; set; }
}
