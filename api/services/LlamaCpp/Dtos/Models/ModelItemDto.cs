namespace api.Services.LlamaCpp.Dtos.Models;

public class ModelItemDto
{
    /// <summary>Modellens navn: --alias, Hugging Face-navnet (fx "ggml-org/gemma-3-4b-it-GGUF:Q4_K_M") eller stien til filen.</summary>
    public string Id { get; set; } = string.Empty;

    public string? OwnedBy { get; set; }

    /// <summary>Modellens data, når den er indlæst. I routertilstand flettes den indlæste instans' data ind.</summary>
    public ModelMetaDto? Meta { get; set; }

    /// <summary>Kun i routertilstand.</summary>
    public ModelStatusDto? Status { get; set; }

    /// <summary>Kun i routertilstand: modellens maksimale kontekst fra GGUF-filen (n_ctx_train), ikke den indlæste.</summary>
    public int? ContextLength { get; set; }

    /// <summary>Kun i routertilstand med download og sletning: om modellen ligger i cachen og kan slettes.</summary>
    public bool? CanRemove { get; set; }

    /// <summary>Kun i routertilstand med --models-memory-margin: målt og beregnet hukommelse.</summary>
    public ModelMemoryDto? Memory { get; set; }
}
