namespace api.Managers.Documents.Dtos;

/// <summary>Ét gennemløb af migrationen til Markdown (step 54): hvor mange filer der blev fundet, lavet om og ikke kunne laves om.</summary>
public class MarkdownMigrationResultDto
{
    public int Found { get; set; }
    public int Converted { get; set; }
    public int Failed { get; set; }
}
