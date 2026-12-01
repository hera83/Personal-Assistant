using System.Text.Json.Serialization;

namespace api.Tools.MailAttachmentSaving.Dtos;

public class SavedMailAttachmentDto
{
    [JsonPropertyName("saved")]
    public bool Saved { get; set; } = true;

    /// <summary>Stien i dokumenterne, fx "Dokumenthotel/Mail/Tilbud.pdf".</summary>
    [JsonPropertyName("path")]
    public string Path { get; set; } = string.Empty;
}
