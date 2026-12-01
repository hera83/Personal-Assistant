namespace web.Services.AssistantApi.Dtos.Common;

/// <summary>
/// En fil fra api, som streames videre til browseren: et dokument eller en Word-eksport (step 25). Content lukker forbindelsen til api, når den
/// lukkes (ApiDownloadStream).
/// </summary>
public class DownloadDto
{
    public Stream Content { get; set; } = Stream.Null;
    public string ContentType { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
}
