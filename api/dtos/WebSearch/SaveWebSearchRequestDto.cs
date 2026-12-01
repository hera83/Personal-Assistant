using System.ComponentModel.DataAnnotations;

namespace api.Dtos.WebSearch;

public class SaveWebSearchRequestDto
{
    [Required]
    [AllowedValues("SearXng", ErrorMessage = "ProviderType skal være SearXng.")]
    public string ProviderType { get; set; } = "SearXng";

    [Required(ErrorMessage = "Skriv adressen på søgetjenesten.")]
    [StringLength(500)]
    public string BaseUrl { get; set; } = string.Empty;

    /// <summary>Keep (behold), Replace (med NewApiKey) eller Clear. Et tomt felt i formularen betyder behold (connections.md regel 3).</summary>
    [AllowedValues("Keep", "Replace", "Clear", ErrorMessage = "ApiKeyChange skal være Keep, Replace eller Clear.")]
    public string ApiKeyChange { get; set; } = "Keep";

    [StringLength(1000)]
    public string? NewApiKey { get; set; }

    /// <summary>Sproget, fx "da" eller "en-US", eller "all" for alle sprog.</summary>
    [Required]
    [RegularExpression("^(all|[a-z]{2}(-[A-Z]{2})?)$", ErrorMessage = "Sproget skal være en sprogkode som da eller en-US, eller all.")]
    public string Language { get; set; } = "da";

    [AllowedValues("Off", "Moderate", "Strict", ErrorMessage = "SafeSearch skal være Off, Moderate eller Strict.")]
    public string SafeSearch { get; set; } = "Moderate";

    [Range(5, 120, ErrorMessage = "Timeout skal være mellem 5 og 120 sekunder.")]
    public int RequestTimeoutSeconds { get; set; } = 15;

    public bool IsActive { get; set; } = true;
}
