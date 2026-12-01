namespace api.Dtos.SystemMail;

/// <summary>Kan systemet sende mails (en aktiv postkasse, der er Systemets afsender)?</summary>
public class GetStatusSystemMailResponseDto
{
    public bool Available { get; set; }
}
