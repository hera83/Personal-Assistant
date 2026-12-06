namespace api.Managers.ReadAloud.Dtos;

/// <summary>Et dokument, der skal læses op (step 56 og 60): stien, hvor oplæsningen starter, og brugerens svar på, hvad der skal springes over.</summary>
public class ReadAloudRequestDto
{
    public string Path { get; set; } = string.Empty;

    /// <summary>Overskriften, oplæsningen starter ved, eller null fra begyndelsen.</summary>
    public string? FromHeading { get; set; }

    /// <summary>
    /// Brugerens svar: alt det, der skal springes over denne gang (en tom liste = læs det hele). Gemmes i profilen for de slags, dokumentet
    /// har. null = brugeren har ikke svaret nu: valget i profilen bruges, eller der spørges.
    /// </summary>
    public List<ReadAloudPartKind>? Skip { get; set; }

    /// <summary>Spørg igen, også om det, brugeren har svaret på før.</summary>
    public bool AskAgain { get; set; }

    /// <summary>Dokumenter, brugeren lige er spurgt om på forbindelsen. Om dem spørges der ikke igen (ingen løkke): de læses op uden at spørge.</summary>
    public IReadOnlyCollection<Guid> RecentlyAsked { get; set; } = [];

    /// <summary>
    /// Mapperne, hvor et navn findes først (step 69: samtalens projekt med undermapper), så »projektbeskrivelsen« er projektets egen. Tom = alle
    /// dokumenter lige.
    /// </summary>
    public IReadOnlyCollection<Guid> PreferFolderIds { get; set; } = [];
}
