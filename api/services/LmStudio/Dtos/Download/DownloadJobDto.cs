namespace api.Services.LmStudio.Dtos.Download;

/// <summary>
/// En download: svaret på POST /api/v1/models/download og GET /api/v1/models/download/status/{job_id}.
/// Status er downloading, paused, completed, failed eller already_downloaded (kun i svaret på POST, og så uden job_id).
/// </summary>
public class DownloadJobDto
{
    public string? JobId { get; set; }
    public string? Status { get; set; }
    public long? TotalSizeBytes { get; set; }
    public long? DownloadedBytes { get; set; }
}
