namespace api.Managers.Documents.Dtos;

/// <summary>
/// En sti til en ny mappe eller fil, som DocumentPathFixer har rettet (step 63): navnene med roden først og det, der blev rettet, som korte
/// sætninger på dansk (tom, når stien var rigtig).
/// </summary>
public class DocumentPathFixDto
{
    public List<string> Names { get; set; } = [];
    public List<string> Changes { get; set; } = [];
}
