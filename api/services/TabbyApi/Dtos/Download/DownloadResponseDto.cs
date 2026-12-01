namespace api.Services.TabbyApi.Dtos.Download;

/// <summary>Svaret, når downloaden er færdig: {"download_path": "models/…"}.</summary>
public class DownloadResponseDto
{
    public string? DownloadPath { get; set; }
}
