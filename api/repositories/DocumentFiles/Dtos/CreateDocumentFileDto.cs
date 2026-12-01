using api.Data.Models;

namespace api.Repositories.DocumentFiles.Dtos;

/// <summary>En ny fil. Indholdet streames til disken. Type og størrelse er tjekket af kalderen (files.md regel 8).</summary>
public class CreateDocumentFileDto
{
    public Guid FolderId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string OriginalFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;

    /// <summary>Endelsen med punktum og små bogstaver, fx ".md". Filen gemmes som &lt;guid&gt;&lt;endelse&gt;.</summary>
    public string Extension { get; set; } = string.Empty;

    public DocumentSource Source { get; set; }
    public Stream Content { get; set; } = Stream.Null;
}
