namespace api.Services.LlamaSwap.Dtos.Models;

/// <summary>meta.llamaswap: type er model, alias, peer, selector eller profile. reasoning er sat for modeller, der tænker.</summary>
public class LlamaSwapMetaDto
{
    public string? Type { get; set; }
    public bool? Reasoning { get; set; }
}
