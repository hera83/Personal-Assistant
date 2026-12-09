using System.Text.RegularExpressions;

namespace api.Managers.Conversations;

/// <summary>
/// Om en besked beder om et diagram (step 95): »vis Mollys blodsukker som et linjediagram«, »lav en graf over skridttallet«, »tegn en kurve«. Så får
/// modellen funktionen Vis diagram med i valget af funktioner (også med et lille kontekstvindue), og tilsynet skubber, hvis svaret ikke viser
/// diagrammet. Ren hjælper uden afhængigheder.
/// </summary>
public static class ChartRequest
{
    /// <summary>Så lang kan en besked være. En længere tekst er som regel et dokument eller en mail, der nævner et diagram, og ikke en bøn om et.</summary>
    public const int MaxChars = 500;

    private const string ChartWord =
        @"(?:(?:søjle|punkt|linje|linie|cirkel|kurve|stolpe|areal|spredning)s?diagram\w*|diagram(?:met|mer|merne)?|graf(?:en|er|erne)?|kurve(?:n|r|rne)?|" +
        @"plot(?:te|tet|ter)?|scatter\s?plot|(?:line|bar|dot|pie|scatter)\s+chart|chart(?:s|et)?)";

    // Diagrammer, funktionen ikke kan tegne (rutediagrammer, UML, Mermaid): det er en tekst eller en tegning, ikke et diagram over tal.
    private static readonly Regex OtherDiagrams = new(
        @"\b(?:flow\s?|sekvens|klasse|arkitektur|netværks|rute|organisations|gantt|tidslinje|stamtræs?|ER-?)\s?-?diagram\w*|\bmermaid\b|\bplantuml\b|\buml\b|\bgenogram\w*",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex Chart = new($@"\b{ChartWord}\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    // »uden diagram«, »ingen graf«, »ikke et diagram«, »lav ikke en graf«.
    private static readonly Regex Negated = new($@"\b(?:uden|ingen|ikke|slet\s+ikke)\b[^.!?\n]{{0,25}}\b{ChartWord}\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    // Et spørgsmål om, hvad et diagram er, er almen viden og ikke en bøn om at få et.
    // »Hvad er Mollys blodsukker som graf?« er derimod en bøn om et diagram.
    private static readonly Regex Knowledge = new(
        $@"\bhvad\s+(?:er|betyder)\s+(?:et|en|ét|en\s+slags)\s+(?:[\p{{L}}-]+\s+)?{ChartWord}\b|\bhvad\s+er\s+forskellen\b|\bforklar\b|" +
        @"\bhvordan\s+(?:laver|tegner|læser|bruger)\s+(?:man|jeg|du)\b|\bhvorfor\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    // Brugeren beder om det: en bydemåde (»vis«, »lav«, »tegn«), »have«, eller diagrammet som formen på det, brugeren vil se (»som et diagram«, »i en graf«).
    private static readonly Regex Asking = new(
        $@"\b(?:vis|vise|viser|lav|lave|laver|tegn|tegne|tegner|plot|plotte|plotter|giv|få|send|hent|generer|generér|opret|byg|præsentér|præsenter|vil\s+have|ønsker|have|make|show|draw|create|give)\b" +
        $@"|\b(?:som|i|med|over|af)\s+(?:(?:et|en|ét|det|den|dit|din)\s+)?(?:[\p{{L}}-]+\s+)?{ChartWord}\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    /// <summary>Om beskeden beder om at få vist tal som et diagram (en graf, en kurve eller et plot).</summary>
    public static bool Asks(string? text)
    {
        if (string.IsNullOrWhiteSpace(text) || text.Length > MaxChars)
        {
            return false;
        }

        var cleaned = OtherDiagrams.Replace(text, " ");
        return Chart.IsMatch(cleaned) && !Negated.IsMatch(cleaned) && !Knowledge.IsMatch(cleaned) && Asking.IsMatch(cleaned);
    }
}
