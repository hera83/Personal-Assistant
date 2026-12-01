namespace api.Managers.Mail.Dtos;

/// <summary>En mail fra systemet, fx et link til at nulstille adgangskoden: én modtager og kun tekst. Lægges aldrig i Sendt.</summary>
public class SystemMailDto
{
    public string To { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
}
