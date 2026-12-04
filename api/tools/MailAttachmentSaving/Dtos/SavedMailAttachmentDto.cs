using System.Text.Json.Serialization;

namespace api.Tools.MailAttachmentSaving.Dtos;

public class SavedMailAttachmentDto
{
    [JsonPropertyName("saved")]
    public bool Saved { get; set; } = true;

    /// <summary>Stien i dokumenterne, fx "Dokumenthotel/Mail/Tilbud.md" for vedhæftningen Tilbud.pdf (step 54: gemt som Markdown).</summary>
    [JsonPropertyName("path")]
    public string Path { get; set; } = string.Empty;

    /// <summary>Originalens endelse, fx ".pdf", eller null, når vedhæftningen var Markdown.</summary>
    [JsonPropertyName("converted_from")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ConvertedFrom { get; set; }

    /// <summary>Det, der ikke kom med i Markdown (fx billeder).</summary>
    [JsonPropertyName("warnings")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public List<string>? Warnings { get; set; }
}
