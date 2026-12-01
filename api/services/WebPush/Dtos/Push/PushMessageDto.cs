using System.Text.Json.Serialization;

namespace api.Services.WebPush.Dtos.Push;

/// <summary>Beskeden, service workeren viser (wwwroot/sw.js i web): titel, kort tekst, siden ved klik og tag (samme tag erstatter).</summary>
public class PushMessageDto
{
    [JsonPropertyName("title")]
    public string Title { get; set; } = string.Empty;

    [JsonPropertyName("body")]
    public string? Body { get; set; }

    [JsonPropertyName("url")]
    public string? Url { get; set; }

    [JsonPropertyName("tag")]
    public string? Tag { get; set; }

    /// <summary>Påmindelser haster (Urgency: high). Andet er normal.</summary>
    [JsonIgnore]
    public bool Urgent { get; set; }
}
