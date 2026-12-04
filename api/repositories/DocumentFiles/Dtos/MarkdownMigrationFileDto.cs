namespace api.Repositories.DocumentFiles.Dtos;

/// <summary>En fil, der endnu ikke er Markdown, og som DocumentMarkdownMigrationWorker skal lave om (step 54). På tværs af brugere.</summary>
public class MarkdownMigrationFileDto
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid FolderId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public int Version { get; set; }
    public bool IsTrashed { get; set; }

    /// <summary>Filen på disken, som konverteringen læser.</summary>
    public string AbsolutePath { get; set; } = string.Empty;
}
