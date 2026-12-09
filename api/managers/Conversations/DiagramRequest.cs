using System.Text.RegularExpressions;

namespace api.Managers.Conversations;

/// <summary>
/// Om en besked beder om et procesdiagram (step 98): »tegn processen som et flowdiagram«, »lav et sekvensdiagram over login«, »visualisér arbejdsgangen«,
/// »vis flowet«. Så får modellen funktionen Vis procesdiagram med i valget af funktioner (også med et lille kontekstvindue), og tilsynet skubber, hvis
/// svaret ikke viser diagrammet. Diagrammer over tal (»vis blodsukkeret som en graf«) er <see cref="ChartRequest"/>. Ren hjælper uden afhængigheder.
/// </summary>
public static class DiagramRequest
{
    /// <summary>Så lang kan en besked være. En længere tekst er som regel et dokument eller en mail, der nævner et flow, og ikke en bøn om et diagram.</summary>
    public const int MaxChars = 600;

    /// <summary>Så lang kan en besked være, når brugeren selv har skrevet Mermaid-koden (ordet mermaid står i beskeden) og vil have den vist.</summary>
    public const int MaxCharsWithCode = 9000;

    // Slags diagram, brugeren nævner med navn. Ordene er sammensat (»flowdiagram«, »flow-diagram«, »flow chart«).
    private const string KindWord =
        @"(?:flow\s?-?\s?(?:chart|diagram)\w*|proces\s?-?\s?(?:diagram|kort|skema)\w*|sekvens\s?-?\s?diagram\w*|sequence\s?-?\s?diagram\w*|" +
        @"tilstands\s?-?\s?diagram\w*|state\s?-?\s?diagram\w*|klasse\s?-?\s?diagram\w*|class\s?-?\s?diagram\w*|entitets\s?-?\s?diagram\w*|" +
        @"ER\s?-?\s?diagram\w*|organisations\s?-?\s?diagram\w*|gantt\w*|tankekort\w*|mind\s?-?\s?map\w*|mermaid\w*|beslutningstræ\w*|swim\s?-?\s?lane\w*|" +
        @"tidslinje\w*|brugerrejse\w*|user\s?journey\w*)";

    // Det, et procesdiagram viser.
    private const string ProcessWord =
        @"(?:process(?:en|er|erne)?|flow(?:et|s)?|workflow(?:et|s)?|forløb(?:et|ene)?|arbejdsgang(?:en|e|ene)?|procedure(?:n|r|rne)?|livscyklus(?:sen)?|sagsgang(?:en)?)";

    private const string ShapeWord = @"(?:diagram(?:met|mer|merne)?|skema(?:et|er)?|skitse(?:n|r)?|tegning(?:en|er)?|illustration(?:en|er)?|figur(?:en|er)?)";

    private const string Verbs =
        @"(?:vis|vise|viser|lav|lave|laver|tegn|tegne|tegner|skitsér|skitser|visualisér|visualiser|illustrér|illustrer|giv|få|send|generer|generér|opret|byg|" +
        @"præsentér|præsenter|vil\s+have|ønsker|have|make|show|draw|create|sketch|visualize|illustrate|give)";

    private static readonly Regex Kind = new($@"\b{KindWord}\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex Verb = new($@"\b{Verbs}\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    // Formen på det, brugeren vil se (»som et flowdiagram«, »i et sekvensdiagram«, »som mermaid«).
    private static readonly Regex AsKind = new($@"\b(?:som|i|med|af|over)\s+(?:(?:et|en|ét|det|den|dit|din)\s+)?(?:[\p{{L}}-]+\s+)?{KindWord}\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    // Processen og en form (»tegn processen som et diagram«, »lav et skema over arbejdsgangen«), kun sammen med en bydemåde.
    private static readonly Regex Process = new($@"\b{ProcessWord}\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex Shape = new($@"\b{ShapeWord}\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    // »tegn flowet«, »visualisér processen«, »skitsér arbejdsgangen« og »vis mig flowet« uden et ord for formen. »vis« kun med flow og proces, for »vis forløbet«
    // kan lige så godt være en oversigt i tekst.
    private static readonly Regex Direct = new(
        $@"\b(?:tegn|tegne|tegner|skitsér|skitser|visualisér|visualiser|illustrér|illustrer|draw|sketch|visualize|illustrate)\s+(?:mig\s+|os\s+|lige\s+)*(?:(?:et|en|det|den|hele|selve)\s+)?(?:[\p{{L}}-]+\s+)?{ProcessWord}\b" +
        @"|\b(?:vis|vise|show)\s+(?:mig\s+|os\s+|lige\s+)*(?:(?:det|den|hele|selve)\s+)?(?:flow(?:et)?|proces(?:sen)?|workflow(?:et)?)\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    // »uden diagram«, »ikke et flowdiagram«, »lav ikke en tegning af processen«.
    private static readonly Regex Negated = new(
        $@"\b(?:uden|ingen|ikke|slet\s+ikke)\b[^.!?\n]{{0,25}}\b(?:{KindWord}|{ShapeWord}|{ProcessWord})\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    // Et spørgsmål om, hvad et flowdiagram er, eller hvordan man laver et, er almen viden og ikke en bøn om at få et.
    private static readonly Regex Knowledge = new(
        $@"\bhvad\s+(?:er|betyder)\s+(?:et|en|ét|en\s+slags)\s+(?:[\p{{L}}-]+\s+)?(?:{KindWord}|{ShapeWord})\b|\bhvad\s+er\s+forskellen\b|\bforklar\b|" +
        @"\bhvordan\s+(?:laver|tegner|læser|bruger)\s+(?:man|jeg|du)\b|\bhvorfor\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex MermaidWord = new(@"\bmermaid\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    /// <summary>Om beskeden beder om at få vist en proces, et flow eller en anden struktur som et diagram (ikke tal, det er <see cref="ChartRequest"/>).</summary>
    public static bool Asks(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        if (text.Length > MaxChars && !(text.Length <= MaxCharsWithCode && MermaidWord.IsMatch(text)))
        {
            return false;
        }

        if (Negated.IsMatch(text) || Knowledge.IsMatch(text))
        {
            return false;
        }

        // Et ord for slagsen (flowdiagram, sekvensdiagram, mermaid …) sammen med en bydemåde eller formen på det, brugeren vil se.
        if (Kind.IsMatch(text) && (Verb.IsMatch(text) || AsKind.IsMatch(text)))
        {
            return true;
        }

        // Processen og et ord for formen (diagram, skema, skitse …) sammen med en bydemåde.
        if (Process.IsMatch(text) && Shape.IsMatch(text) && Verb.IsMatch(text))
        {
            return true;
        }

        return Direct.IsMatch(text);
    }
}
