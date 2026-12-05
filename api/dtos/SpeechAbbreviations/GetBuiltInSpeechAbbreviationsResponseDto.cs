namespace api.Dtos.SpeechAbbreviations;

/// <summary>En indbygget forkortelse med alle dens stavemåder.</summary>
public class GetBuiltInSpeechAbbreviationsResponseDto
{
    /// <summary>Stavemåderne, fx "f.eks." og "fx".</summary>
    public List<string> Abbreviations { get; set; } = [];

    public string Expansion { get; set; } = string.Empty;
}
