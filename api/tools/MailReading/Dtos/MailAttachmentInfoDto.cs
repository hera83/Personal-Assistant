using System.Text.Json.Serialization;

namespace api.Tools.MailReading.Dtos;

public class MailAttachmentInfoDto
{
    [JsonPropertyName("attachmentId")]
    public Guid AttachmentId { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty;

    [JsonPropertyName("sizeBytes")]
    public long SizeBytes { get; set; }
}
