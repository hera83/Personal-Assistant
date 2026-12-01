namespace api.Services.LocalAi.Dtos.Gallery;

/// <summary>GET /models/jobs/{uuid}: et job i galleriet. Færdigt, når processed er true. Fejlet, når error er sat.</summary>
public class JobStatusResponseDto
{
    public bool Processed { get; set; }
    public string? Error { get; set; }
    public string? Message { get; set; }
    public double? Progress { get; set; }
    public long? CurrentBytes { get; set; }
    public long? TotalBytes { get; set; }
    public bool? Cancelled { get; set; }
}
