namespace api.Managers.Documents.Dtos;

/// <summary>Et dokument, hvis navn passer til eller ligner det, brugeren sagde (step 62).</summary>
public class DocumentNameMatchDto
{
    public Guid FileId { get; set; }

    /// <summary>Den fulde sti, fx "Dokumenthotel/Opskrifter/Rabarbertærte.md".</summary>
    public string Path { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    /// <summary>Mappen, fx "Dokumenthotel/Opskrifter".</summary>
    public string FolderPath { get; set; } = string.Empty;

    public DocumentMatchKind Kind { get; set; }

    /// <summary>Fra 0 til 1 (DocumentNameMatcher.Score). 1 for Exact.</summary>
    public double Score { get; set; }
}
