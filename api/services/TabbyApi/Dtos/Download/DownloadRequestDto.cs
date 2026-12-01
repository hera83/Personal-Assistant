namespace api.Services.TabbyApi.Dtos.Download;

/// <summary>POST /v1/download: et repository på Hugging Face og evt. en branch (fx "4.0bpw").</summary>
public class DownloadRequestDto
{
    public string RepoId { get; set; } = string.Empty;
    public string? Revision { get; set; }
}
