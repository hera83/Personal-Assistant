namespace web.Services.AssistantApi.Dtos.SystemMail;

/// <summary>Kan api sende systemets mails (en aktiv postkasse, der er Systemets afsender)?</summary>
public class SystemMailStatusDto
{
    public bool Available { get; set; }
}
