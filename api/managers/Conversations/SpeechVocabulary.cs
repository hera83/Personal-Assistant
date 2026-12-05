using api.Repositories.SpeechAbbreviations.Dtos;
using api.Repositories.SpeechAbbreviations.Interfaces;

namespace api.Managers.Conversations;

/// <summary>
/// Forkortelserne til en brugers oplæsning (step 58): brugerens egne før de indbyggede. Bruges af svarene (ConversationManager) og
/// oplæsningen af dokumenter (ReadAloudManager) med deres eget repository, fordi managers ikke kalder hinanden (managers.md regel 6).
/// </summary>
public static class SpeechVocabulary
{
    /// <summary>Den indbyggede liste, når brugeren ikke har egne forkortelser. Ellers brugerens egne først, så de vinder.</summary>
    public static async Task<SpeechAbbreviationMatcher> ForUserAsync(Guid userId, ISpeechAbbreviationRepository speechAbbreviations,
        CancellationToken cancellationToken = default)
    {
        var own = await speechAbbreviations.GetAllAsync(userId, cancellationToken);
        return For(own);
    }

    /// <summary>Forkortelserne ud fra brugerens liste.</summary>
    public static SpeechAbbreviationMatcher For(IReadOnlyCollection<SpeechAbbreviationDto> own) =>
        own.Count == 0 ? SpeechAbbreviationMatcher.BuiltIn : new SpeechAbbreviationMatcher(own.Select(ToAbbreviation).Concat(SpeechAbbreviations.BuiltIn));

    public static SpeechAbbreviation ToAbbreviation(SpeechAbbreviationDto dto) =>
        new(dto.Abbreviation, dto.Expansion, CaseSensitive: IsUpperCase(dto.Abbreviation));

    /// <summary>
    /// En forkortelse med kun store bogstaver ("EU", "CPR") passer kun med store bogstaver, så "eu" i en sætning ikke ændres. Alle
    /// andre ("pa", "Mvh") passer uden forskel på store og små bogstaver.
    /// </summary>
    public static bool IsUpperCase(string abbreviation)
    {
        var letters = abbreviation.Where(char.IsLetter).ToList();
        return letters.Count > 0 && letters.All(char.IsUpper);
    }
}
