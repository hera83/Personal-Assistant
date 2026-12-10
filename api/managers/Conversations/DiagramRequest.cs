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

    // Hvordan noget gøres (step 101): »hvordan man måler blodsukker«, »hvordan jeg skifter en sensor«, »trinene i at …«, »fremgangsmåden for …«, »sådan bestiller man …«. Det er en
    // proces, selv om ordet proces ikke står der, og et »diagram over hvordan man …« er derfor et procesdiagram og ikke et diagram over tal. »hvordan jeg har sovet« og
    // »hvordan det er gået« er tal og regnes ikke med.
    private const string HowToWord =
        @"(?:hvordan\s+(?:man|jeg|vi|du|ens|folk)\s+(?!(?:har|havde|er|var)\b)\p{L}+|hvorledes\s+(?:man|jeg|vi|du)\s+(?!(?:har|havde|er|var)\b)\p{L}+|" +
        @"trin(?:ene|nene)?|fremgangsmåde(?:n|r|rne)?|trin\s+for\s+trin|step[\s-]by[\s-]step|vejledning(?:en|er)?|instruktion(?:en|er)?|" +
        @"sådan\s+(?:gør|laver|opretter|tager|måler|skifter|bestiller|sætter|kommer|får|bruger|installerer|bliver|booker|søger|ansøger))";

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

    private static readonly Regex HowTo = new($@"\b{HowToWord}\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    // Et tegneord og hvordan noget gøres uden et ord for formen: »visualisér hvordan man tager en blodprøve«, »tegn trinene i at skifte en sensor«.
    private static readonly Regex DrawHowTo = new(
        $@"\b(?:tegn|tegne|tegner|skitsér|skitser|visualisér|visualiser|illustrér|illustrer|draw|sketch|visualize|illustrate)\b[^.!?\n]{{0,60}}\b{HowToWord}\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    // »lav et flow over hvordan man …«, »giv mig et flow for …«: flowet som det, brugeren vil have (ikke »lav et flow i Power Automate«), kun med over, for, af eller »der viser«.
    private static readonly Regex MakeFlow = new(
        @"\b(?:lav|lave|laver|giv|få|byg|opret|make|create|give)\s+(?:mig\s+|os\s+|lige\s+)*(?:et|det|ét)\s+(?:[\p{L}-]+\s+)?(?:work)?flow(?:et)?\s+(?:over|for|af|der\s+viser|som\s+viser|that\s+shows)\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    // »tegn flowet«, »visualisér processen«, »skitsér arbejdsgangen« og »vis mig flowet« uden et ord for formen. »vis« kun med flow og proces, for »vis forløbet«
    // kan lige så godt være en oversigt i tekst.
    private static readonly Regex Direct = new(
        $@"\b(?:tegn|tegne|tegner|skitsér|skitser|visualisér|visualiser|illustrér|illustrer|draw|sketch|visualize|illustrate)\s+(?:mig\s+|os\s+|lige\s+)*(?:(?:et|en|det|den|hele|selve)\s+)?(?:[\p{{L}}-]+\s+)?{ProcessWord}\b" +
        @"|\b(?:vis|vise|show)\s+(?:mig\s+|os\s+|lige\s+)*(?:(?:det|den|hele|selve)\s+)?(?:flow(?:et)?|proces(?:sen)?|workflow(?:et)?)\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    // »uden diagram«, »ikke et flowdiagram«, »lav ikke en tegning af processen«. Ikke »kan du ikke lave et diagram?« (step 101): det er en høflig bøn, ikke en afvisning.
    private static readonly Regex Negated = new(
        $@"(?<!\b(?:kan|kunne|vil|ville|gider|må|skal|skulle)\s+(?:du|i|de|man)\s+)\b(?:uden|ingen|ikke|slet\s+ikke)\b[^.!?\n]{{0,25}}\b(?:{KindWord}|{ShapeWord}|{ProcessWord})\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);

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

        // Processen og et ord for formen (diagram, skema, skitse …) sammen med en bydemåde. Step 101: også hvordan noget gøres (»et diagram over hvordan man måler
        // blodsukker«), for brugeren siger sjældent ordet proces.
        if ((Process.IsMatch(text) || HowTo.IsMatch(text)) && Shape.IsMatch(text) && Verb.IsMatch(text))
        {
            return true;
        }

        return Direct.IsMatch(text) || MakeFlow.IsMatch(text) || DrawHowTo.IsMatch(text);
    }

    /// <summary>Så lang kan en opfølgning være (»Ret det, så der også er et trin …«, »Tegn det som et diagram.«).</summary>
    public const int MaxFollowUpChars = 300;

    // Step 100: en rettelse af det diagram, assistenten lige har vist (»Ret det, så der også er et trin, hvor kunden får en mail«, »Tilføj et trin«,
    // »Fjern boksen«, »Lav det om«). Rettelsen skal nævne en del af diagrammet (diagram, flow, proces, trin, boks, node, pil, forgrening), ellers kan »Tilføj det
    // til kalenderen« lige efter et diagram blive en bøn om et nyt.
    private const string ChangeVerb =
        @"(?:ret|rette|ændr|ændre|tilføj|tilføje|fjern|fjerne|udvid|udvide|opdatér|opdater|opdatere|rediger|redigere|flyt|flytte|indsæt|indsætte|skift|skifte|" +
        @"erstat|erstatte|justér|juster|udbyg|forkort|forenkl|forenkle|make|change|add|remove|update|edit|fix)";

    private const string DiagramPart =
        @"(?:diagram\w*|flow\w*|proces\w*|tegning\w*|skitse\w*|trin\w*|boks\w*|node\w*|pil\w*|forgrening\w*|gren|sporet|step|steps)";

    private static readonly Regex Change = new(
        $@"\b{ChangeVerb}\b[^.!?\n]{{0,100}}\b{DiagramPart}\b|\b(?:lav|tegn|vis|make|draw)\s+(?:det|den|diagrammet|flowet|processen)\s+(?:om|igen|på\s+ny|again)\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    // Formen alene (»tegn det som et diagram«, »vis det som en skitse«), uden et ord for processen. Kun efter en forklaring af en proces (LooksLikeProcess).
    private static readonly Regex BareShape = new($@"\b{Verbs}\b[^.!?\n]{{0,40}}\b{ShapeWord}\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    // Ord og linjer, en forklaring af en proces har: rækkefølgen (først, derefter, til sidst), grenene (hvis, ellers, enten) og punkter i en liste.
    private static readonly Regex ProcessMarker = new(
        @"\b(?:først|derefter|dernæst|bagefter|herefter|efterfølgende|til\s+sidst|trin|fase|så\s+enten|enten|ellers|hvis|proces\w*|arbejdsgang\w*|flow\w*|forløb\w*|" +
        @"first|then|next|finally|otherwise)\b|^\s*(?:\d+[.)]|[-*•])\s",
        RegexOptions.IgnoreCase | RegexOptions.Multiline | RegexOptions.Compiled);

    private static readonly Regex Numbers = new(@"\d+[.,]?\d*", RegexOptions.Compiled);

    // Nummeret foran et punkt i en nummereret liste (»1. «, »2) «) er ikke et tal i teksten. Ellers er en liste med fire trin ikke længere en proces.
    private static readonly Regex ListNumber = new(@"^[ \t]*\d+[.)][ \t]", RegexOptions.Multiline | RegexOptions.Compiled);

    private static int CountNumbers(string? text) =>
        string.IsNullOrWhiteSpace(text) ? 0 : Numbers.Matches(ListNumber.Replace(text, string.Empty)).Count;

    /// <summary>Så mange tal kan en forklaring have og stadig være en proces og ikke tal, der skal vises som et diagram over tal (<see cref="ChartRequest"/>).</summary>
    public const int MaxNumbersInProcess = 4;

    /// <summary>
    /// Om en tekst forklarer en proces (step 100): mindst to ord eller punkter, der hører til en rækkefølge eller en forgrening, og ikke mange tal. Efter sådan
    /// et svar er »tegn det som et diagram« et procesdiagram og ikke et diagram over tal. Ren hjælper.
    /// </summary>
    public static bool LooksLikeProcess(string? text) => LooksLikeProcess(text, null);

    /// <summary>
    /// Som <see cref="LooksLikeProcess(string?)"/> for to tekster sammen: assistentens forrige svar og brugerens forrige besked. Brugeren forklarer ofte selv
    /// processen (»Når en kunde bestiller, tjekker vi lageret. Hvis varen er på lager …«), og assistenten svarer kort (»Det lyder fornuftigt.«), så markørerne
    /// står i den ene eller den anden, og tallene tælles for dem begge.
    /// </summary>
    public static bool LooksLikeProcess(string? first, string? second)
    {
        var length = (first?.Length ?? 0) + (second?.Length ?? 0);
        if (length < 80)
        {
            return false;
        }

        var markers = (string.IsNullOrWhiteSpace(first) ? 0 : ProcessMarker.Matches(first).Count) +
                      (string.IsNullOrWhiteSpace(second) ? 0 : ProcessMarker.Matches(second).Count);
        return markers >= 2 && CountNumbers(first) + CountNumbers(second) < MaxNumbersInProcess;
    }

    /// <summary>
    /// Om beskeden beder om et procesdiagram i samtalens sammenhæng (step 100), også uden et ord for processen: en rettelse af det diagram, det forrige
    /// svar viste (<paramref name="previousAnswerShowedDiagram"/>), eller »tegn det som et diagram« lige efter en forklaring af en proces (assistentens forrige
    /// svar og brugerens forrige besked, <paramref name="previousUserText"/>), hvor det forrige svar ikke brugte funktioner (<paramref name="previousAnswerUsedTools"/>), så det ikke var tal. Ellers som <see cref="Asks"/>.
    /// </summary>
    public static bool AsksInConversation(string? text, string? previousAssistantText, string? previousUserText, bool previousAnswerUsedTools,
        bool previousAnswerShowedDiagram)
    {
        if (Asks(text))
        {
            return true;
        }

        if (string.IsNullOrWhiteSpace(text) || text.Length > MaxFollowUpChars || Negated.IsMatch(text) || Knowledge.IsMatch(text))
        {
            return false;
        }

        if (previousAnswerShowedDiagram && Change.IsMatch(text))
        {
            return true;
        }

        return !previousAnswerUsedTools && BareShape.IsMatch(text) && LooksLikeProcess(previousAssistantText, previousUserText);
    }

    // Ord, der ikke er et emne: bydemåderne, formen, processen og de små ord. Det, der er tilbage, er det, der skal tegnes.
    private static readonly Regex Word = new(@"\p{L}[\p{L}\p{N}'-]*", RegexOptions.Compiled);

    private static readonly HashSet<string> SmallWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "et", "en", "ét", "det", "den", "dette", "denne", "de", "som", "i", "af", "over", "for", "at", "til", "mig", "os", "lige", "jeg", "vil", "gerne", "kan",
        "du", "ikke", "med", "og", "så", "har", "være", "skal", "her", "på", "om", "ud", "fra", "nu", "bare", "venligst", "tak", "hele", "selve", "mine", "min",
        "vores", "dit", "din", "the", "a", "an", "of", "to", "for", "me", "please", "as", "it", "this", "that"
    };

    /// <summary>
    /// Om beskeden og samtalen har noget at tegne (step 100): beskeden har mindst ét ord ud over bydemåden, formen og ordet for processen (»tegn processen for at
    /// oprette en påmindelse som et flowdiagram«), eller det forrige svar er en længere tekst (mindst 150 tegn), eller brugerens forrige besked er (mindst 60 tegn).
    /// Så er et spørgsmål fra modellen (»Hvad skal diagrammet hedde?«) ikke på sin plads, og den skal tegne. Uden noget at tegne (»Tegn processen som et
    /// flowdiagram«) får spørgsmålet lov at stå. Ren hjælper.
    /// </summary>
    public static bool HasMaterial(string? text, string? previousAssistantText, string? previousUserText)
    {
        if (previousAssistantText is { Length: >= 150 } || previousUserText is { Length: >= 60 })
        {
            return true;
        }

        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        // Selve ordene for slagsen og processen fjernes først, så »flow-diagram« og »procesdiagram« ikke tæller som emner.
        var rest = Kind.Replace(text, " ");
        return Word.Matches(rest).Select(x => x.Value).Any(x => x.Length > 1 && !SmallWords.Contains(x) && !Verb.IsMatch(x) && !Process.IsMatch(x) && !Shape.IsMatch(x));
    }
}
