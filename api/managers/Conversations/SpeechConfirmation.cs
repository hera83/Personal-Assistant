using System.Text.RegularExpressions;

namespace api.Managers.Conversations;

/// <summary>
/// Svaret på en bekræftelse med stemmen (ren hjælper): "ja", "gør det" eller "okay" godkender, og "nej", "stop" eller et "ikke"
/// i de første ord afviser. Alt andet er ikke et svar, og kortet på skærmen venter stadig. Assistenten har læst handlingen op først,
/// fordi andre i rummet også kan svare (step 12, Beslutninger).
/// </summary>
public static partial class SpeechConfirmation
{
    /// <summary>Kun de første ord tæller, så "ja, men hvad koster det" er et ja, og en længere sætning ikke bliver tolket.</summary>
    private const int WordsToRead = 4;

    private static readonly HashSet<string> Yes = new(StringComparer.Ordinal)
    {
        "ja", "jo", "jep", "jamen", "yes", "okay", "ok", "godkend", "godkendt", "gør", "fint", "selvfølgelig", "gerne", "kør"
    };

    private static readonly HashSet<string> No = new(StringComparer.Ordinal)
    {
        "nej", "nix", "no", "afvis", "afvist", "stop", "lad", "annuller", "annullér", "fortryd", "ikke", "vent"
    };

    /// <summary>true for et ja, false for et nej, og null, når teksten ikke er et svar.</summary>
    public static bool? Parse(string text)
    {
        var words = NonWord().Split(text.ToLowerInvariant()).Where(x => x.Length > 0).Take(WordsToRead).ToList();
        if (words.Count == 0)
        {
            return null;
        }

        if (words.Any(No.Contains))
        {
            return false;
        }

        return Yes.Contains(words[0]) ? true : null;
    }

    [GeneratedRegex(@"[^\p{L}\p{N}]+")]
    private static partial Regex NonWord();
}
