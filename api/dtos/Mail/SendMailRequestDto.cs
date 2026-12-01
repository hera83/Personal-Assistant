using System.ComponentModel.DataAnnotations;

namespace api.Dtos.Mail;

/// <summary>
/// En mail fra brugeren (Del i web): modtagere, emne, tekst og filer fra brugerens dokumenter. Ejeren sender fra assistentens postkasse, og andre
/// fra Systemets afsender med ReplyTo som deres egen adresse.
/// </summary>
public class SendMailRequestDto
{
    [Required]
    [MinLength(1, ErrorMessage = "Skriv mindst én modtager.")]
    public List<string> To { get; set; } = [];

    public List<string> Cc { get; set; } = [];

    [Required(ErrorMessage = "Skriv et emne.")]
    [StringLength(500)]
    public string Subject { get; set; } = string.Empty;

    [StringLength(100_000)]
    public string Body { get; set; } = string.Empty;

    public List<Guid> DocumentFileIds { get; set; } = [];

    [StringLength(254)]
    public string? ReplyTo { get; set; }
}
