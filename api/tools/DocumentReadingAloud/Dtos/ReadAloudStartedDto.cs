namespace api.Tools.DocumentReadingAloud.Dtos;

/// <summary>
/// Resultatet af read_document_aloud (step 56): dokumentet, hvor oplæsningen starter, hvor lang den er, og en besked til modellen. Dokumentets
/// tekst kommer bevidst ikke med: den læses op i browseren og går aldrig til modellen.
/// </summary>
public class ReadAloudStartedDto
{
    /// <summary>Dokumentets fulde sti, fx "Dokumenthotel/Planer/Plan.md".</summary>
    public string Path { get; set; } = string.Empty;

    /// <summary>Filens navn, som det står på kortet i chatten.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Overskriften, oplæsningen starter ved, eller null fra begyndelsen.</summary>
    public string? StartHeading { get; set; }

    public int Sentences { get; set; }
    public int EstimatedMinutes { get; set; }
    public string Message { get; set; } = string.Empty;
}
