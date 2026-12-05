using api.Managers.Conversations;
using api.Repositories.SpeechAbbreviations.Dtos;

namespace api.Dtos.SpeechAbbreviations;

public static class SpeechAbbreviationsMapper
{
    /// <summary>Starter med et bogstav eller tal. Derefter bogstaver, tal, punktum, skråstreg, &amp;, apostrof, bindestreg og mellemrum.</summary>
    public const string AbbreviationPattern = @"^\s*[\p{L}\p{N}][\p{L}\p{N}./&'\s-]*$";

    public const string AbbreviationMessage =
        "Forkortelsen skal starte med et bogstav eller et tal og må kun indeholde bogstaver, tal, punktum, skråstreg, &, apostrof og bindestreg.";

    public static T Fill<T>(this SpeechAbbreviationDto abbreviation, T target) where T : SpeechAbbreviationItemDto
    {
        target.Id = abbreviation.Id;
        target.Abbreviation = abbreviation.Abbreviation;
        target.Expansion = abbreviation.Expansion;
        target.MatchCase = SpeechVocabulary.IsUpperCase(abbreviation.Abbreviation);
        target.CreatedAt = abbreviation.CreatedAt;
        target.UpdatedAt = abbreviation.UpdatedAt;
        return target;
    }

    public static SaveSpeechAbbreviationDto ToSaveSpeechAbbreviationDto(this CreateSpeechAbbreviationsRequestDto request) =>
        new() { Abbreviation = request.Abbreviation, Expansion = request.Expansion };

    public static SaveSpeechAbbreviationDto ToSaveSpeechAbbreviationDto(this UpdateSpeechAbbreviationsRequestDto request) =>
        new() { Abbreviation = request.Abbreviation, Expansion = request.Expansion };

    /// <summary>Den indbyggede liste med stavemåderne samlet pr. betydning, i listens rækkefølge.</summary>
    public static List<GetBuiltInSpeechAbbreviationsResponseDto> ToGetBuiltInSpeechAbbreviationsResponseDtos(this IEnumerable<SpeechAbbreviation> builtIn) =>
        builtIn
            .GroupBy(x => x.Expansion)
            .Select(x => new GetBuiltInSpeechAbbreviationsResponseDto { Expansion = x.Key, Abbreviations = x.Select(y => y.Abbreviation).ToList() })
            .ToList();
}
