namespace api.Repositories.WorkFiles.Dtos;

/// <summary>Hvor meget en bruger har i arbejdsmappen: antal filer og deres samlede størrelse i bytes.</summary>
public class WorkFileUsageDto
{
    public int Count { get; set; }
    public long TotalBytes { get; set; }
}
