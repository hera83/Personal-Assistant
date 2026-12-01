namespace api.Repositories.DocumentFiles.Dtos;

/// <summary>Filen på disken til download. AbsolutePath forlader aldrig api.</summary>
public class DocumentFileContentDto
{
    public string AbsolutePath { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
}
