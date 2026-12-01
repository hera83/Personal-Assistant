using System.Text.Json.Serialization;

namespace api.Tools.MailSending.Dtos;

/// <summary>En sendt mail til modellen: hvem den gik til, og om kopien kom i Sendt.</summary>
public class SentMailToolResultDto
{
    [JsonPropertyName("sent")]
    public bool Sent { get; set; } = true;

    [JsonPropertyName("from")]
    public string From { get; set; } = string.Empty;

    [JsonPropertyName("to")]
    public List<string> To { get; set; } = [];

    [JsonPropertyName("cc")]
    public List<string> Cc { get; set; } = [];

    [JsonPropertyName("subject")]
    public string Subject { get; set; } = string.Empty;

    [JsonPropertyName("attachments")]
    public List<string> Attachments { get; set; } = [];

    [JsonPropertyName("savedToSent")]
    public bool SavedToSent { get; set; }

    [JsonPropertyName("note")]
    public string? Note { get; set; }
}
