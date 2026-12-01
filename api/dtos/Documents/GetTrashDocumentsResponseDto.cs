namespace api.Dtos.Documents;

/// <summary>Papirkurven. RetentionDays er Documents:TrashRetentionDays (0 = tømmes aldrig automatisk).</summary>
public class GetTrashDocumentsResponseDto
{
    public List<TrashItemDto> Items { get; set; } = [];
    public int RetentionDays { get; set; }
}
