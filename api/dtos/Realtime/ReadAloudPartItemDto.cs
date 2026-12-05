namespace api.Dtos.Realtime;

/// <summary>
/// Den del af dokumentet, der læses nu (step 61). Kind er section (et afsnit fra overskrift til overskrift), toc (indholdsfortegnelsen), table,
/// references (kildelisten eller fodnoterne) eller appendix (et bilag), og Title er overskriften eller tabellens titel (tom uden en).
/// </summary>
public class ReadAloudPartItemDto
{
    public string Kind { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
}
