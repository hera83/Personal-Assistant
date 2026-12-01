namespace web.Services.AssistantApi.Dtos.Documents;

public class DocumentTrashItemDto
{
    public Guid Id { get; set; }
    public bool IsFolder { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
    public long? SizeBytes { get; set; }
    public DateTime DeletedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }
}
