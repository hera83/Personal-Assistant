namespace api.Repositories.WorkFiles.Dtos;

/// <summary>En fil, der allerede er tjekket (navn, UTF-8 og størrelse, files.md regel 8). Indholdet læses som stream.</summary>
public class SaveWorkFileDto
{
    public string Name { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public Stream Content { get; set; } = Stream.Null;
}
