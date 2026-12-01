namespace api.Services.TabbyApi.Dtos.Models;

public class ModelItemDto
{
    /// <summary>Stien i forhold til model_dir, fx "nested-model/exl3/4bpw". Samme navn bruges, når modellen indlæses.</summary>
    public string Id { get; set; } = string.Empty;

    public ModelMetaDto? Meta { get; set; }

    /// <summary>Kontekstvinduet, modellen er indlæst med (max_seq_len). null, når modellen ikke er indlæst.</summary>
    public int? MaxModelLen { get; set; }
}
