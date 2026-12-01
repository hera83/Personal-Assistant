using System.Text.Json.Serialization;

namespace api.Tools.MailDeleting.Dtos;

public class DeletedMailDto
{
    [JsonPropertyName("deleted")]
    public bool Deleted { get; set; } = true;

    [JsonPropertyName("subject")]
    public string Subject { get; set; } = string.Empty;

    [JsonPropertyName("note")]
    public string Note { get; set; } = "The mail was moved to the trash on the mail server.";
}
