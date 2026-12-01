namespace web.Services.AssistantApi;

public class AssistantApiSettings
{
    /// <summary>Adressen på api, fx http://localhost:5101 lokalt eller http://api:5000 i Docker.</summary>
    public string BaseUrl { get; set; } = string.Empty;

    /// <summary>En standard-nøgle fra api med rettigheden "Må handle på vegne af brugere". Secret.</summary>
    public string? ApiKey { get; set; }

    public int RequestTimeoutSeconds { get; set; } = 30;
}
