using System.Text.Json.Serialization;

namespace api.Tools.MailReading.Dtos;

/// <summary>En mail til modellen: afsender, modtagere, tidspunkt, emne, tekst fra offset og vedhæftningerne.</summary>
public class MailContentDto
{
    [JsonPropertyName("mailId")]
    public Guid MailId { get; set; }

    [JsonPropertyName("from")]
    public string From { get; set; } = string.Empty;

    [JsonPropertyName("to")]
    public List<string> To { get; set; } = [];

    [JsonPropertyName("cc")]
    public List<string> Cc { get; set; } = [];

    [JsonPropertyName("received")]
    public string Received { get; set; } = string.Empty;

    [JsonPropertyName("subject")]
    public string Subject { get; set; } = string.Empty;

    [JsonPropertyName("text")]
    public string Text { get; set; } = string.Empty;

    [JsonPropertyName("offset")]
    public int Offset { get; set; }

    [JsonPropertyName("next_offset")]
    public int? NextOffset { get; set; }

    [JsonPropertyName("attachments")]
    public List<MailAttachmentInfoDto> Attachments { get; set; } = [];

    [JsonPropertyName("note")]
    public string Note { get; set; } = string.Empty;
}
