using System.Text.RegularExpressions;

namespace api.Services.SherpaAsr;

/// <summary>
/// Rydder teksten fra en Whisper-model op (step 28). Whisper kan gentage det samme ord, til den løber tør for tokens ("betalelsen betalelsen …"),
/// og finde på tekstning som "Danske tekster af Nicolai Winther", når lyden er utydelig. Spiket (spikes/asr) fandt begge dele. Ren hjælper.
/// </summary>
public static partial class SherpaAsrText
{
    /// <summary>Teksten uden løkker og uden tekstning.</summary>
    public static string Clean(string text) => RemoveCredits(CollapseLoops(text)).Trim();

    /// <summary>
    /// Klipper gentagelser væk: en tegnfølge på mindst 2 bogstaver, der gentages 4 gange eller mere i træk, og en ordfølge på 1-4 ord, der
    /// gentages mindst 3 gange i træk. Den første forekomst bliver.
    /// </summary>
    public static string CollapseLoops(string text)
    {
        var result = CharLoop().Replace(text, "$1");
        return WordLoop().Replace(result, "$1");
    }

    /// <summary>Fjerner sætninger, der er tekstning eller tak for at se med (set i Whisper-svar på støj og stilhed).</summary>
    public static string RemoveCredits(string text)
    {
        var sentences = SentenceEnd().Split(text);
        return string.Join(' ', sentences.Where(sentence => !Credit().IsMatch(sentence)).Select(sentence => sentence.Trim()).Where(sentence => sentence.Length > 0));
    }

    [GeneratedRegex(@"(\p{L}{2,}?)\1{3,}\p{L}*", RegexOptions.IgnoreCase)]
    private static partial Regex CharLoop();

    [GeneratedRegex(@"\b(\p{L}+(?:\s+\p{L}+){0,3})(?:[\s,.]+\1\b){2,}", RegexOptions.IgnoreCase)]
    private static partial Regex WordLoop();

    [GeneratedRegex(@"(?<=[.!?])\s+")]
    private static partial Regex SentenceEnd();

    [GeneratedRegex(@"\b(danske tekster af|tekstet af|teksting av|undertekster af|amara\.org|subtitles? by|subtitled by|thanks for watching|tak fordi du (så|kiggede|lyttede)|tak for (at se|at have set|at lytte))", RegexOptions.IgnoreCase)]
    private static partial Regex Credit();
}
