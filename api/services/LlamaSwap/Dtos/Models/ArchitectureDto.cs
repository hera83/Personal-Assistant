namespace api.Services.LlamaSwap.Dtos.Models;

/// <summary>Modellens input, fx ["text", "image"].</summary>
public class ArchitectureDto
{
    public List<string> InputModalities { get; set; } = [];
}
