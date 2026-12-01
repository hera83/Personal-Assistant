using System.Text.Json.Serialization;

namespace api.Tools.MailReading.Dtos;

/// <summary>Mails til modellen, de nyeste først.</summary>
public class MailListDto
{
    [JsonPropertyName("mails")]
    public List<MailSummaryDto> Mails { get; set; } = [];

    [JsonPropertyName("total")]
    public int Total { get; set; }

    [JsonPropertyName("unread")]
    public int Unread { get; set; }

    [JsonPropertyName("note")]
    public string? Note { get; set; }
}
