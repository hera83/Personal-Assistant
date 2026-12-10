using System.Text.RegularExpressions;
using api.Tools.Chart;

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

    // Diagrammer, funktionen ikke kan tegne (rutediagrammer, UML): det er en tekst eller en tegning, ikke et diagram over tal. Procesdiagrammer og Mermaid
    // er funktionen Vis procesdiagram (DiagramRequest, step 98).
    private static readonly Regex OtherDiagrams = new(
        @"\b(?:flow\s?|proces\s?|sekvens|sequence\s?|tilstands|state\s?|entitets|klasse|class\s?|arkitektur|netværks|rute|organisations|gantt|tidslinje|stamtræs?|ER-?)\s?-?diagram\w*|\bmermaid\b|\bplantuml\b|\buml\b|\bgenogram\w*|\bflow\s?chart\w*",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    // Mermaid er altid et procesdiagram og aldrig tal. Knappen Ret diagrammet i chatten (step 99) sender en besked med Mermaids fejltekst, som kan have ordet
    // »diagrammet« i sig, og den må ikke også blive en bøn om et diagram over tal.
    private static readonly Regex MermaidWord = new(@"\bmermaid\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex Chart = new($@"\b{ChartWord}\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    // »uden diagram«, »ingen graf«, »ikke et diagram«, »lav ikke en graf«. Ikke »kan du ikke lave en graf?« (step 101): det er en høflig bøn, ikke en afvisning.
    private static readonly Regex Negated = new(
        $@"(?<!\b(?:kan|kunne|vil|ville|gider|må|skal|skulle)\s+(?:du|i|de|man)\s+)\b(?:uden|ingen|ikke|slet\s+ikke)\b[^.!?\n]{{0,25}}\b{ChartWord}\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);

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

    // Formen alene (step 97): »vis blodsukkeret som prikker«, »som søjler«. Ordet diagram mangler, men det er stadig en bøn om at få tal vist. »som punkter« er med vilje ikke med,
    // for det betyder oftere punktopstillinger (»skriv det som punkter«).
    private static readonly Regex ShapeOnly = new(
        @"\b(?:vis|vise|viser|lav|lave|laver|tegn|tegne|tegner|giv|få|send|have|show|draw|make)\b[^.!?\n]{0,150}\bsom\s+(?:nogle\s+|en\s+række\s+)?(?:prikker|søjler|stolper)\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex ShapeNegated = new(@"\b(?:uden|ikke)\b[^.!?\n]{0,20}\bsom\s+(?:nogle\s+)?(?:prikker|søjler|stolper)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    // Brugerens egne ord for slags diagram (step 97). Rækkefølgen er søjler, punkter og linje, så »søjlediagram med punkter« bliver søjler.
    private static readonly Regex BarKind = new(@"søjle|stolpe|\bbar\s?chart|\bcolumn\s?chart", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex ScatterKind = new(
        @"punkt\w*diagram|punktplot|spredning\w*|\bpunkter(?:ne)?\b|\bprik\w*|\bscatter|\bdot\s?(?:chart|plot)", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex LineKind = new(@"lin(?:je|ie)\w*|\bkurve\w*|\bline\s?chart", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    /// <summary>
    /// Den slags diagram, beskeden selv nævner: <see cref="ChartBuilder.Bar"/>, <see cref="ChartBuilder.Scatter"/> eller <see cref="ChartBuilder.Line"/>,
    /// eller null, når der kun står diagram eller graf (step 97). Modellen glemmer ofte at skrive type, og så er det brugerens ord, der gælder.
    /// </summary>
    public static string? RequestedKind(string? text)
    {
        if (string.IsNullOrWhiteSpace(text) || text.Length > MaxChars)
        {
            return null;
        }

        var cleaned = OtherDiagrams.Replace(text, " ");
        return BarKind.IsMatch(cleaned) ? ChartBuilder.Bar
            : ScatterKind.IsMatch(cleaned) ? ChartBuilder.Scatter
            : LineKind.IsMatch(cleaned) ? ChartBuilder.Line
            : null;
    }

    /// <summary>Om beskeden beder om at få vist tal som et diagram (en graf, en kurve eller et plot).</summary>
    public static bool Asks(string? text)
    {
        if (string.IsNullOrWhiteSpace(text) || text.Length > MaxChars)
        {
            return false;
        }

        if (MermaidWord.IsMatch(text))
        {
            return false;
        }

        var cleaned = OtherDiagrams.Replace(text, " ");
        if (Chart.IsMatch(cleaned))
        {
            return !Negated.IsMatch(cleaned) && !Knowledge.IsMatch(cleaned) && Asking.IsMatch(cleaned);
        }

        return ShapeOnly.IsMatch(cleaned) && !ShapeNegated.IsMatch(cleaned) && !Knowledge.IsMatch(cleaned);
    }
}
