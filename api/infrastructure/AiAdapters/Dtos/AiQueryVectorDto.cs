namespace api.Infrastructure.AiAdapters.Dtos;

/// <summary>
/// En søgnings embedding (step 25), beregnet med rollen Embeddings af kalderen (managers/Embeddings/EmbeddingQuery), så repositories kan søge
/// hybridt uden at kalde en AI-server. Kun gemte vektorer med samme Model sammenlignes, og kun dem med cosinus mindst MinSimilarity tæller.
/// </summary>
public class AiQueryVectorDto
{
    /// <summary>Serverens id og modellens navn (EmbeddingQuery.ModelKey).</summary>
    public string Model { get; set; } = string.Empty;

    /// <summary>Den normaliserede vektor.</summary>
    public float[] Values { get; set; } = [];

    /// <summary>Embeddings:MinSimilarity.</summary>
    public double MinSimilarity { get; set; }
}
