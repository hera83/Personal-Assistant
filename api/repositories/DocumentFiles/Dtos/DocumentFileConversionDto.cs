namespace api.Repositories.DocumentFiles.Dtos;

/// <summary>Hvordan en fil blev Markdown, eller hvorfor den ikke kunne (step 54).</summary>
public class DocumentFileConversionDto
{
    public Guid DocumentFileId { get; set; }

    /// <summary>Endelsen på originalen, fx ".docx". Tom for en fil uden endelse.</summary>
    public string ConvertedFrom { get; set; } = string.Empty;

    /// <summary>Versionen, originalen er gemt som (kun når en eksisterende fil er lavet om), eller null.</summary>
    public int? OriginalVersion { get; set; }

    /// <summary>Id'et på originalens version, når den stadig findes (de ældste versioner ryddes op efter 20), eller null.</summary>
    public Guid? OriginalVersionId { get; set; }

    public List<string> Warnings { get; set; } = [];

    /// <summary>Hvorfor filen ikke kunne laves om til Markdown, eller null.</summary>
    public string? Error { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
