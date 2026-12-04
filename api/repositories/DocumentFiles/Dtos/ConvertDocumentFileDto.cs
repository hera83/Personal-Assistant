namespace api.Repositories.DocumentFiles.Dtos;

/// <summary>
/// En eksisterende fil, der laves om til Markdown (step 54): det nuværende indhold bliver en version med sin egen type, og filen får
/// Markdown, det nye navn og en række i DocumentFileConversions. Sker kun, når filen stadig har ExpectedVersion.
/// </summary>
public class ConvertDocumentFileDto
{
    public Guid UserId { get; set; }
    public Guid Id { get; set; }
    public int ExpectedVersion { get; set; }

    /// <summary>Filens navn, da den blev læst. Er den omdøbt imens, laves den om næste gang.</summary>
    public string ExpectedName { get; set; } = string.Empty;

    /// <summary>
    /// Det nye navn med endelsen .md. Er det taget af en anden fil i mappen (også i papirkurven) eller står det i TakenNames, får det
    /// NameLabel i en parentes, fx "Rapport (fra pdf).md".
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Navne, der også er taget i mappen, fx undermapperne.</summary>
    public List<string> TakenNames { get; set; } = [];

    public string? NameLabel { get; set; }

    /// <summary>Endelsen på originalen, fx ".pdf".</summary>
    public string ConvertedFrom { get; set; } = string.Empty;

    public List<string> Warnings { get; set; } = [];

    /// <summary>Markdown som UTF-8.</summary>
    public Stream Content { get; set; } = Stream.Null;
}
