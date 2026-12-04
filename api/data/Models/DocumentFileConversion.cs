namespace api.Data.Models;

/// <summary>
/// Hvordan en fil blev Markdown (step 54): én række pr. fil, der er lavet om fra et andet format, ved upload, fra en mail eller af
/// DocumentMarkdownMigrationWorker. En fil, der ikke kunne laves om, har Error og FailedVersion, så jobbet ikke prøver den igen.
/// Ejes af filen og dens repository (repositories.md regel 4) og slettes med filen (cascade). En egen tabel og ikke kolonner på
/// DocumentFiles, fordi SQLite bygger tabellen om, når kolonner ændres, og søgeindeksets triggere på DocumentFiles ikke må forsvinde.
/// </summary>
public class DocumentFileConversion : EntityBase
{
    public Guid UserId { get; set; }
    public Guid DocumentFileId { get; set; }
    public DocumentFile? DocumentFile { get; set; }

    /// <summary>Endelsen på originalen med punktum og små bogstaver, fx ".docx". Tom for en fil uden endelse.</summary>
    public string ConvertedFrom { get; set; } = string.Empty;

    /// <summary>Versionen, originalen blev gemt som, da en eksisterende fil blev lavet om. null ved upload, hvor originalen ikke gemmes.</summary>
    public int? OriginalVersion { get; set; }

    /// <summary>Advarslerne fra konverteringen, én pr. linje (fx "2 billeder kom ikke med."), eller null.</summary>
    public string? Warnings { get; set; }

    /// <summary>Hvorfor filen ikke kunne laves om, eller null.</summary>
    public string? Error { get; set; }

    /// <summary>Filens version, da konverteringen fejlede. Jobbet prøver ikke den samme version igen.</summary>
    public int? FailedVersion { get; set; }
}
