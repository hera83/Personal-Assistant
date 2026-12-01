namespace api.Services.LocalAi.Dtos.Gallery;

/// <summary>POST /models/apply: en model fra galleriet, fx "localai@bert-embeddings".</summary>
public class ApplyModelRequestDto
{
    public string Id { get; set; } = string.Empty;
}
