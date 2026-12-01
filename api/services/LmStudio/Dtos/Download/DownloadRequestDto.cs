namespace api.Services.LmStudio.Dtos.Download;

/// <summary>POST /api/v1/models/download: et id fra LM Studio's katalog (fx "ibm/granite-4-micro") eller et link til Hugging Face.</summary>
public class DownloadRequestDto
{
    public string Model { get; set; } = string.Empty;
}
