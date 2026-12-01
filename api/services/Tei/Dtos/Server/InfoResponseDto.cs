namespace api.Services.Tei.Dtos.Server;

/// <summary>GET /info: modellen, dens type, den største input og versionen. Kræver nøglen, når serveren har en.</summary>
public class InfoResponseDto
{
    public string ModelId { get; set; } = string.Empty;

    /// <summary>Navnet, modellen kaldes med (fra TEI 1.9). Ellers model_id.</summary>
    public string? ServedModelName { get; set; }

    /// <summary>Ét af felterne embedding, classifier eller reranker.</summary>
    public ModelTypeDto? ModelType { get; set; }

    /// <summary>Den største input i tokens. Længere tekst afkortes (fra TEI 1.9 som standard).</summary>
    public int? MaxInputLength { get; set; }

    public string? Version { get; set; }

    /// <summary>Kun TGI har feltet router. Bruges til at skelne TEI fra TGI.</summary>
    public string? Router { get; set; }
}
