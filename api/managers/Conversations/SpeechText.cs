using System.Globalization;
using System.Text.RegularExpressions;

namespace api.Managers.Conversations;

/// <summary>
/// Tekst til oplæsning (ren hjælper). Svarene er Markdown, og det, der kun er til at se på (fremhævning, links, kildehenvisninger,
/// kodeblokke, tabeller og emojis), læses ikke op. Teksten fra tale ind renses for anførselstegn om hele svaret.
/// </summary>
public static partial class SpeechText
{
    /// <summary>Det, der læses op af en sætning fra svaret. Tom, når der intet er at sige (fx en kodeblok eller en tabellinje).</summary>
    public static string FromMarkdown(string text)
    {
        var spoken = text.Trim();
        if (spoken.StartsWith("```", StringComparison.Ordinal) || TableSeparator().IsMatch(spoken))
        {
            return string.Empty;
        }

        spoken = Image().Replace(spoken, string.Empty);
        spoken = Link().Replace(spoken, "$1");
        spoken = Url().Replace(spoken, string.Empty);
        spoken = SourceReference().Replace(spoken, string.Empty);
        spoken = InlineCode().Replace(spoken, "$1");
        spoken = HtmlTag().Replace(spoken, string.Empty);
        spoken = Heading().Replace(spoken, string.Empty);
        spoken = Blockquote().Replace(spoken, string.Empty);
        spoken = ListMarker().Replace(spoken, string.Empty);
        if (spoken.StartsWith('|'))
        {
            spoken = string.Join(", ", spoken.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
        }

        spoken = spoken.Replace("**", string.Empty).Replace("__", string.Empty).Replace("~~", string.Empty).Replace("*", string.Empty);
        spoken = UnderscoreEmphasis().Replace(spoken, "$1");
        spoken = new string(spoken.Where(c => !IsDecoration(c)).ToArray());
        spoken = Whitespace().Replace(spoken, " ").Trim();
        return spoken.Any(char.IsLetterOrDigit) ? spoken : string.Empty;
    }

    /// <summary>
    /// Teksten fra tale ind uden anførselstegn om hele teksten og uden ekstra mellemrum. Tom, når der ingen ord er, eller når
    /// modellen har gentaget instruksen i stedet for at skrive, hvad den hørte. Det sker med meget kort lyd, fx "ja" (livetesten i step 12).
    /// </summary>
    public static string CleanTranscript(string text)
    {
        var cleaned = Whitespace().Replace(text, " ").Trim().Trim('"', '“', '”', '„', '«', '»', '\'').Trim();
        return cleaned.Any(char.IsLetterOrDigit) && !IsInstructionEcho(cleaned) && !IsNoSpeechComment(cleaned) ? cleaned : string.Empty;
    }

    /// <summary>Ordene fra instruksen (AiSpeech.DanishTranscriptionInstructions) uden mellemrum, som ingen siger i en samtale.</summary>
    private static readonly string[] InstructionMarkers = ["lydenordret", "transskriberedetekst", "skrivtalmedcifre"];

    private static bool IsInstructionEcho(string text)
    {
        var letters = new string(text.ToLowerInvariant().Replace('é', 'e').Where(char.IsLetter).ToArray());
        return InstructionMarkers.Any(letters.Contains);
    }

    /// <summary>Det, modellen siger, når den ikke kan transskribere, fx "Jeg kan ikke transskribere lyden." eller "I cannot transcribe this audio."</summary>
    private static readonly string[] CannotPhrases =
        ["kan ikke", "ikke muligt", "umuligt", "intet at", "cannot", "can't", "can not", "unable", "not possible"];

    /// <summary>
    /// En kommentar fra modellen i stedet for det, der blev sagt, er ingen tale. Med en rigtig mikrofon svarede modellen fx
    /// "Jeg kan ikke transskribere lyden.", som så blev en besked fra brugeren (efter step 12). Mønstrene er snævre, så brugerens egne
    /// sætninger bliver: "Kan du transskribere mødet?", "Lyden virker ikke." og "Det er der ingen tale om." er tale.
    /// </summary>
    private static bool IsNoSpeechComment(string text)
    {
        var lower = text.ToLowerInvariant();
        return NonSpeechTag().IsMatch(lower) ||
               (lower.Contains("transskri") || lower.Contains("transcri")) && CannotPhrases.Any(lower.Contains) ||
               NoSpeech().IsMatch(lower);
    }

    /// <summary>Variationsvælgeren, der gør et tegn til en emoji (U+FE0F).</summary>
    private const char EmojiPresentation = (char)0xFE0F;

    /// <summary>
    /// Emojis og andre symboler, der ikke kan læses op. Valuta og matematiske tegn (%, kr, +) bliver, og gradtegnet (°) bliver, så
    /// <see cref="SpeechNormalizer"/> kan læse "20 °C" som "tyve grader" (step 57).
    /// </summary>
    private static bool IsDecoration(char c) =>
        char.IsSurrogate(c) || c == EmojiPresentation || c != '°' && CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.OtherSymbol;

    [GeneratedRegex(@"!\[[^\]]*\]\([^)]*\)")]
    private static partial Regex Image();

    [GeneratedRegex(@"\[([^\]]+)\]\([^)]*\)")]
    private static partial Regex Link();

    [GeneratedRegex(@"https?://\S+")]
    private static partial Regex Url();

    [GeneratedRegex(@"\s*\[\d+(?:\s*,\s*\d+)*\]")]
    private static partial Regex SourceReference();

    [GeneratedRegex(@"`([^`]*)`")]
    private static partial Regex InlineCode();

    [GeneratedRegex(@"<[^>]+>")]
    private static partial Regex HtmlTag();

    [GeneratedRegex(@"^#{1,6}\s+")]
    private static partial Regex Heading();

    [GeneratedRegex(@"^>\s?")]
    private static partial Regex Blockquote();

    // Punkttegn og numre i lister. Et tal med punktum fjernes kun før et stort bogstav, så "24. december" bliver.
    [GeneratedRegex(@"^(?:[-*+•]\s+|\d+[.)]\s+(?=\p{Lu}))")]
    private static partial Regex ListMarker();

    [GeneratedRegex(@"^\|?\s*:?-{3,}")]
    private static partial Regex TableSeparator();

    [GeneratedRegex(@"(?<![\p{L}\p{N}])_([^_]+)_(?![\p{L}\p{N}])")]
    private static partial Regex UnderscoreEmphasis();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();

    // Et mærke alene i klammer, parentes eller stjerner: "[musik]", "(stilhed)", "*uforståeligt*".
    [GeneratedRegex(@"^[\[(*]+[^\[\]()*]{1,40}[\])*]+[.!]?$")]
    private static partial Regex NonSpeechTag();

    // Hele svaret siger, at der ingen tale er: "Ingen tale.", "Der er ingen tale i lyden.", "Lyden indeholder ingen tale.", "No speech."
    [GeneratedRegex(@"^(?:(?:der er |lyden indeholder |optagelsen indeholder )?(?:ingen|ikke nogen) (?:hørbar |tydelig )?tale(?: i (?:lyden|optagelsen|lydfilen))?|(?:there is |the audio contains )?no (?:audible |intelligible )?speech(?: in (?:the|this) (?:audio|recording))?)[.!]?$")]
    private static partial Regex NoSpeech();
}
