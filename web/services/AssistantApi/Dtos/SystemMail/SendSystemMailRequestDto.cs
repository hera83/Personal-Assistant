namespace web.Services.AssistantApi.Dtos.SystemMail;

/// <summary>En mail fra systemet til én modtager, kun tekst (fx linket til Glemt adgangskode?).</summary>
public class SendSystemMailRequestDto
{
    public string To { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
}
