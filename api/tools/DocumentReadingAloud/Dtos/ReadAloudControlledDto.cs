namespace api.Tools.DocumentReadingAloud.Dtos;

/// <summary>
/// Resultatet af control_read_aloud (step 56): hvad der skete, og hvor langt oplæsningen var nået. Efter skip (step 61) siger Skipped, hvad der
/// blev sprunget over, og Finished, om oplæsningen er færdig, fordi der ikke var mere efter det.
/// </summary>
public class ReadAloudControlledDto
{
    public string Path { get; set; } = string.Empty;

    /// <summary>pause, resume, skip eller stop.</summary>
    public string Action { get; set; } = string.Empty;

    /// <summary>Sætningen, oplæsningen er ved (1-baseret).</summary>
    public int Sentence { get; set; }

    public int Sentences { get; set; }

    /// <summary>skip: delen, der blev sprunget over, i bestemt form, fx "tabellen vedrørende Budget".</summary>
    public string? Skipped { get; set; }

    /// <summary>skip: oplæsningen er færdig, fordi der ikke var mere efter delen.</summary>
    public bool Finished { get; set; }

    public string Message { get; set; } = string.Empty;
}
