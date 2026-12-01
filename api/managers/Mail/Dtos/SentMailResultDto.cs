namespace api.Managers.Mail.Dtos;

/// <summary>En sendt mail: id'et til adgangsloggen, afsenderen, modtagerne, og om kopien kom i Sendt (Note forklarer, hvis ikke).</summary>
public class SentMailResultDto
{
    public Guid SentMailId { get; set; }
    public string From { get; set; } = string.Empty;
    public List<string> To { get; set; } = [];
    public List<string> Cc { get; set; } = [];
    public string Subject { get; set; } = string.Empty;
    public List<string> Attachments { get; set; } = [];
    public bool SavedToSent { get; set; }
    public string? Note { get; set; }
}
