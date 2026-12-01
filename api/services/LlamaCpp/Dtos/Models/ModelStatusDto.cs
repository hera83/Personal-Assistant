namespace api.Services.LlamaCpp.Dtos.Models;

/// <summary>En models tilstand i routertilstand: downloading, incomplete, downloaded, unloaded, loading, loaded eller sleeping.</summary>
public class ModelStatusDto
{
    public string Value { get; set; } = string.Empty;

    /// <summary>Sat, når indlæsningen fejlede (value er så unloaded).</summary>
    public bool? Failed { get; set; }

    public int? ExitCode { get; set; }

    /// <summary>Under download: hver fil med hentet og samlet antal bytes.</summary>
    public Dictionary<string, DownloadProgressDto>? Progress { get; set; }
}
