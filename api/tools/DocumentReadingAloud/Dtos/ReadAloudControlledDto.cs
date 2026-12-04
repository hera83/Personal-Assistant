namespace api.Tools.DocumentReadingAloud.Dtos;

/// <summary>Resultatet af control_read_aloud (step 56): hvad der skete, og hvor langt oplæsningen var nået.</summary>
public class ReadAloudControlledDto
{
    public string Path { get; set; } = string.Empty;

    /// <summary>pause, resume eller stop.</summary>
    public string Action { get; set; } = string.Empty;

    /// <summary>Sætningen, oplæsningen er ved (1-baseret).</summary>
    public int Sentence { get; set; }

    public int Sentences { get; set; }
    public string Message { get; set; } = string.Empty;
}
