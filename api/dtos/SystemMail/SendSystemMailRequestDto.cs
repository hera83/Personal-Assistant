using System.ComponentModel.DataAnnotations;

namespace api.Dtos.SystemMail;

/// <summary>En mail fra systemet til én modtager, kun tekst, fx et link til at nulstille adgangskoden. Lægges aldrig i Sendt og logges uden indhold.</summary>
public class SendSystemMailRequestDto
{
    [Required]
    [StringLength(254)]
    public string To { get; set; } = string.Empty;

    [Required]
    [StringLength(500)]
    public string Subject { get; set; } = string.Empty;

    [Required]
    [StringLength(20_000)]
    public string Body { get; set; } = string.Empty;
}
