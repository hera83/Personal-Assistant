namespace api.Managers.Documents.Dtos;

public class DocumentTrashDto
{
    public List<DocumentTrashItemDto> Items { get; set; } = [];

    /// <summary>Documents:TrashRetentionDays. 0 betyder, at papirkurven aldrig tømmes automatisk.</summary>
    public int RetentionDays { get; set; }
}
