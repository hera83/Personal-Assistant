namespace api.Tools.DocumentReading.Dtos;

/// <summary>Resultatet af find_document (step 62): dokumenterne, hvis navn passer til eller ligner det, brugeren sagde, og en besked til modellen.</summary>
public class FoundDocumentsDto
{
    public string Query { get; set; } = string.Empty;
    public List<FoundDocumentDto> Documents { get; set; } = [];
    public string Message { get; set; } = string.Empty;
}
