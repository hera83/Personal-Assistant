namespace api.Infrastructure.AiAdapters.Dtos;

public class AiEmbeddingResultDto
{
    /// <summary>Én vektor pr. input, i samme rækkefølge.</summary>
    public List<float[]> Vectors { get; set; } = [];
}
