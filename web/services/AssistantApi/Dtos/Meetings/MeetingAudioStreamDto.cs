namespace web.Services.AssistantApi.Dtos.Meetings;

/// <summary>Mødets lyd fra api som en stream med svaret på en Range-forespørgsel (206 og Content-Range), så afspilleren kan springe.</summary>
public class MeetingAudioStreamDto
{
    public Stream Content { get; set; } = Stream.Null;
    public string ContentType { get; set; } = "audio/ogg";

    /// <summary>200 for hele filen eller 206 for et stykke.</summary>
    public int StatusCode { get; set; } = 200;

    public long? ContentLength { get; set; }
    public string? ContentRange { get; set; }
}
