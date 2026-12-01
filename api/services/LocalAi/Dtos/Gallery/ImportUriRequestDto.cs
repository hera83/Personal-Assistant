namespace api.Services.LocalAi.Dtos.Gallery;

/// <summary>POST /models/import-uri: en model fra Hugging Face eller en URL, fx "huggingface://owner/repo".</summary>
public class ImportUriRequestDto
{
    public string Uri { get; set; } = string.Empty;
}
