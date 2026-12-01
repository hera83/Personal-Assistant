using System.Text.Json.Serialization;

namespace api.Tools.MailReading.Dtos;

/// <summary>En mail i en liste: id, afsender, emne, tidspunkt i dansk tid og starten af teksten.</summary>
public class MailSummaryDto
{
    [JsonPropertyName("mailId")]
    public Guid MailId { get; set; }

    [JsonPropertyName("from")]
    public string From { get; set; } = string.Empty;

    [JsonPropertyName("subject")]
    public string Subject { get; set; } = string.Empty;

    [JsonPropertyName("received")]
    public string Received { get; set; } = string.Empty;

    [JsonPropertyName("weekday")]
    public string Weekday { get; set; } = string.Empty;

    [JsonPropertyName("unread")]
    public bool Unread { get; set; }

    [JsonPropertyName("attachments")]
    public int Attachments { get; set; }

    [JsonPropertyName("snippet")]
    public string Snippet { get; set; } = string.Empty;
}
