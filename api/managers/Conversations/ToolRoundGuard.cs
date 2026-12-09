using System.Text.RegularExpressions;

namespace api.Managers.Conversations;

/// <summary>
/// Tilsynet i værktøjsløkken (step 35). Løkken fortsætter, til modellen svarer uden kald, men en lille model holder ofte op uden at have svaret:
/// den skriver, at den vil bruge et værktøj, og kalder det ikke, den skriver selve kaldet som tekst (<c>{"tool_calls": …}</c>), den spørger om lov
/// til at slå noget op, eller den svarer slet ikke, efter at et værktøj har givet den resultatet (livetesten mod gemma4:e4b-it-qat: 16 af 30 svar
/// kaldte aldrig et værktøj, og 3 stod i stå efter et kald). Efter en runde uden kald afgør NudgeFor, om modellen er færdig. Er den ikke det, får
/// den en skjult besked, og runden køres igen (højst Tools:MaxNudgesPerAnswer gange pr. svar). Beskeden gemmes og vises aldrig.
/// Ren hjælper uden afhængigheder.
/// </summary>
public static class ToolRoundGuard
{
    /// <summary>En funktion, modellen kan kalde: dens navn og værktøjets visningsnavn (de to navne, modellen ser og skriver).</summary>
    public sealed record Offered(string Function, string DisplayName);

    /// <summary>Hvorfor runden ikke er et færdigt svar.</summary>
    public enum Reason
    {
        /// <summary>Ingen tekst og intet kald.</summary>
        Empty,

        /// <summary>Selve kaldet står som tekst (JSON eller en kaldskabelon).</summary>
        TextCall,

        /// <summary>Teksten nævner en funktion, der ikke er kaldt i svaret.</summary>
        MentionsTool,

        /// <summary>Teksten siger, at assistenten vil, skal eller kan slå noget op, uden at den gør det.</summary>
        Announces,

        /// <summary>
        /// Vurderingen (step 40) sagde, at opgaven kræver værktøjer, men svaret har ikke kaldt noget og er ikke et spørgsmål til brugeren. Grundlinjen:
        /// gemma4:e4b-it-qat opdigtede en kalender og en oprettet påmindelse uden at kalde en funktion.
        /// </summary>
        ExpectedCall,

        /// <summary>
        /// Teksten siger, at noget er gjort ("jeg har oprettet påmindelsen", "aftalen er booket"), men ingen funktion er kaldt i svaret. Grundlinjen i
        /// step 38: gemma4:e4b-it-qat påstod en oprettet påmindelse uden at kalde en funktion i to af tre svar.
        /// </summary>
        ClaimsDone
    }

    // Skubbene (step 39) er instrukser og ikke irettesættelser. Grundlinjen i step 38 og brugerens samtale viste, at en lille model svarer på en
    // irettesættelse ("Du har ikke …") med en undskyldning ("Jeg beklager igen. Jeg har forstået instruktionen …"). Arbejdet er stille nu, så
    // teksten i en runde, der får et skub, vises ikke, men den neutrale tekst giver også et bedre svar i runden efter.

    /// <summary>Hvad modellen får at vide (skjult, rolle bruger), når den ikke har svaret, efter at den har fået resultater fra værktøjer.</summary>
    public const string AfterResultsMessage =
        "Fortsæt: brug resultaterne fra funktionerne, og skriv det endelige svar til brugeren. Mangler du noget, så kald den næste funktion med et rigtigt kald.";

    /// <summary>Hvad modellen får at vide, når den slet ikke svarede.</summary>
    public const string NoAnswerMessage =
        "Fortsæt: skriv det endelige svar til brugeren, eller kald en funktion med et rigtigt kald, hvis du har brug for en.";

    /// <summary>Hvad modellen får at vide, når den skrev om en funktion, men ikke kaldte den.</summary>
    public const string NotCalledMessage =
        "Fortsæt: kald funktionen nu med et rigtigt kald, uden at skrive om den og uden at skrive kaldet som tekst, og skriv først svaret, når du har resultatet. " +
        "Skal du ikke bruge en funktion, så skriv det endelige svar direkte.";

    /// <summary>Hvad modellen får at vide, når opgaven kræver en funktion, og svaret ikke har kaldt en.</summary>
    public const string ExpectedCallMessage =
        "Fortsæt: opgaven kræver en funktion, så kald den nu med et rigtigt kald. Det, du mangler (id'er, navne og lister), finder du selv med funktionerne. " +
        "Spørg kun brugeren om det, ingen funktion kan finde.";

    // Skubbene til dokumentopgaver (step 65). Målingen efter step 64 (gemma4:e4b-it-qat) viste, at det generelle skub ikke var nok: til »gem en kort
    // rapport om varmepumper« spurgte modellen tre gange, hvad rapporten skulle indeholde, fordi »spørg kun om det, ingen funktion kan finde« passer
    // på indhold, og til »fortæl kort, hvad dokumentet handler om« spurgte den, hvad brugeren ville vide. Skubbet siger derfor, hvad opgaven er.

    /// <summary>Skubbet, når brugeren har bedt om at få et dokument læst op, og svaret ikke har kaldt en funktion.</summary>
    public const string ReadAloudTaskMessage =
        "Fortsæt: brugeren har bedt dig læse et dokument op. Kald read_document_aloud nu med et rigtigt kald og ikke som tekst, med stien fra titeltræet " +
        "eller navnet, som brugeren sagde det, så finder funktionen det dokument, der ligner. Spørg ikke, hvor det ligger, eller hvad det hedder.";

    /// <summary>
    /// Skubbet til en oplæsning i en samtale i et projekt (step 69): som ReadAloudTaskMessage, og projektbeskrivelsen læses op uden sti, og projektets
    /// egne filer findes først.
    /// </summary>
    public const string ReadAloudProjectTaskMessage = ReadAloudTaskMessage +
        " Samtalen hører til et projekt: udelad path for at læse projektbeskrivelsen op, og et navn findes først blandt projektets filer.";

    /// <summary>
    /// Skubbet, når brugeren har svaret på spørgsmålet om, hvad der skal springes over i oplæsningen af dokumentet på path, og svaret ikke har
    /// kaldt en funktion (step 65). Stien står i skubbet, fordi modellen ellers skrev kaldet som tekst.
    /// </summary>
    public static string ReadAloudAnswerMessage(string path) =>
        $"Fortsæt: brugeren har svaret på dit spørgsmål om oplæsningen af \"{path}\". Kald read_document_aloud nu med et rigtigt kald og ikke som " +
        $"tekst, med path \"{path}\" og skip med det, brugeren vil have sprunget over, eller en tom liste, hvis det hele skal læses op.";

    /// <summary>Skubbet, når brugeren har bedt om at få noget skrevet og gemt, og svaret ikke har kaldt en funktion.</summary>
    public const string SaveTaskMessage =
        "Fortsæt: brugeren har bedt dig skrive og gemme noget. Skriv selv indholdet ud fra samtalen, dokumenterne og din egen viden, og gem det nu med " +
        "create_file med et rigtigt kald og ikke som tekst (stien starter med Dokumenthotel, hvis brugeren ikke har sagt andet, og filen hedder .md). " +
        "Spørg ikke om indhold, form, navn eller mappe.";

    /// <summary>Skubbet, når beskeden handler om brugerens dokumenter, og svaret ikke har kaldt en funktion.</summary>
    public const string DocumentTaskMessage =
        "Fortsæt: beskeden handler om brugerens dokumenter. Find dokumentet i titeltræet før beskeden eller med find_document, læs det med read_file, " +
        "og svar ud fra det, med rigtige kald og ikke som tekst. Spørg ikke, hvor det ligger, hvad det hedder, eller hvad brugeren vil vide.";

    /// <summary>
    /// Skubbet, når brugeren har bedt om at få noget skrevet i projektbeskrivelsen, og svaret ikke har kaldt update_project_brief (step 71). Målingen:
    /// gemma4:e4b-it-qat læste projektbeskrivelsen og svarede »Jeg har opdateret projektbeskrivelsen …« uden at skrive noget.
    /// </summary>
    public const string BriefTaskMessage =
        "Fortsæt: brugeren har bedt dig skrive i projektbeskrivelsen. Kald update_project_brief nu med et rigtigt kald og ikke som tekst, med " +
        "afsnittet (Formål, Baggrund, Mål, Krav og idéer, Beslutninger, Åbne spørgsmål eller Næste skridt) og teksten skrevet ud fra beskeden. " +
        "Spørg ikke om lov, og sig først, at det er skrevet, når funktionen har svaret.";

    /// <summary>
    /// Skubbet, når brugeren har bedt om at få tilføjet en note i projektet, og svaret ikke har kaldt add_project_note (step 71). Målingen:
    /// gemma4:e4b-it-qat svarede »Du er blevet mindet om, at du skal ringe …« uden at tilføje noten.
    /// </summary>
    public const string NoteTaskMessage =
        "Fortsæt: brugeren har bedt dig tilføje en note i projektet. Kald add_project_note nu med et rigtigt kald og ikke som tekst, med noten " +
        "skrevet ud fra beskeden. Spørg ikke om lov, og sig først, at noten er tilføjet, når funktionen har svaret.";

    /// <summary>
    /// Skubbet, når brugeren har bedt om at få gemt en oplysning om en person, og svaret ikke har kaldt add_person_fact (step 79). Loggen 2026-12-08:
    /// »gem« blev en dokumentopgave, og gemma4:e4b-it-qat forsøgte at oprette en rapport med create_file.
    /// </summary>
    public const string PersonFactTaskMessage =
        "Fortsæt: brugeren har bedt dig gemme en oplysning om en person i personregistret. Kald add_person_fact nu med et rigtigt kald og ikke som " +
        "tekst, med personen (navnet, et relationsord som »min datter«, eller »mig« for brugeren selv) og oplysningen som én kort sætning skrevet ud " +
        "fra beskeden. Findes personen ikke, så opret den med create_person. Gem det ikke som et dokument, og sig først, at det er gemt, når " +
        "funktionen har svaret.";

    /// <summary>
    /// Skubbet, når brugeren har bedt om at få gemt et id eller en anden teknisk oplysning på en person, og svaret ikke har kaldt save_technical_note
    /// (step 79). Loggen 2026-12-08: »Find hende i Dexcom og gem hendes id« blev en dokumentopgave.
    /// </summary>
    public const string TechnicalNoteTaskMessage =
        "Fortsæt: brugeren har bedt dig gemme en teknisk oplysning på en person, fx et id i en ekstern funktion. Kald save_technical_note nu med et " +
        "rigtigt kald og ikke som tekst, med personen (navnet, et relationsord som »min datter«, eller »mig« for brugeren selv) og noten som én kort, " +
        "konkret sætning med id'er og funktionsnavne, som de står i samtalen. Mangler du id'et, så find det først med funktionerne. Er det en " +
        "almindelig oplysning om personen, så brug add_person_fact. Gem det ikke som et dokument, og sig først, at det er gemt, når funktionen har svaret.";

    /// <summary>
    /// Skubbet, når brugeren har bedt om en påmindelse, og svaret ikke har kaldt create_reminder (step 93). Brugeren oplevede, at »husk mig på …« blev
    /// gemt i hukommelsen i stedet for at blive en påmindelse med notifikation og push.
    /// </summary>
    public const string ReminderTaskMessage =
        "Fortsæt: brugeren har bedt dig om en rigtig påmindelse, der kommer som notifikation og push. Kald create_reminder nu med et rigtigt kald og " +
        "ikke som tekst, med text (hvad brugeren skal mindes om, kort og i brugerens ord) og tidspunktet som enten inMinutes (»om 10 minutter« er " +
        "10) eller dueAt (kun klokkeslættet som 15:00, når brugeren siger et klokkeslæt, ellers dansk tid som YYYY-MM-DDTHH:mm ud fra datoen " +
        "før brugerens besked). Gem det ikke i hukommelsen. Mangler beskeden et tidspunkt, så spørg kun om det. Sig først, at påmindelsen er " +
        "oprettet, når funktionen har svaret.";

    // Step 93: en påmindelse »er sat«, »oprettes«, »jeg minder dig om det«, »du får besked« eller »jeg husker det« uden et kald af create_reminder.
    private static readonly Regex ReminderClaim = new(
        @"\bpåmindelse\w*\s+(?:er|bliver|blev)\s+(?:nu\s+)?(?:sat|oprettet|lagt|registreret|indstillet|tilføjet|gemt)\b" +
        @"|\b(?:jeg\s+(?:har|har\s+nu|har\s+lige)|har\s+jeg)\s+(?:nu\s+|lige\s+)?(?:sat|oprettet|lavet|tilføjet|noteret|husket)\b" +
        @"|\bjeg\s+(?:minder|vil\s+minde|skal\s+minde|husker|noterer)\s+(?:dig|det)\b|\bdu\s+(?:bliver|vil\s+blive)\s+mindet\b" +
        @"|\bdu\s+får\s+(?:en\s+)?(?:påmindelse|besked|notifikation|push)\b|\b(?:jeg\s+giver\s+dig|du\s+får)\s+besked\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex SentenceSplit = new(@"[^.!?\n]+[.!?]*", RegexOptions.Compiled);

    /// <summary>
    /// Om teksten siger, at en påmindelse er oprettet eller sat, eller at assistenten minder om det eller husker det (step 93), sætning for sætning og
    /// ikke i et spørgsmål (»Hvornår skal jeg minde dig om det?«). Samtalen bruger det kun i en påmindelsesopgave uden et kald af create_reminder,
    /// så det er en påstand, der ikke passer.
    /// </summary>
    public static bool ClaimsReminder(string roundText) =>
        SentenceSplit.Matches(roundText).Select(x => x.Value.Trim()).Any(x => x.Length > 0 && !x.EndsWith('?') && ReminderClaim.IsMatch(x));

    /// <summary>
    /// Skubbet, når brugeren har bedt om et diagram, og svaret ikke har kaldt show_chart (step 95). Tallene tages fra det forrige svar med from, x og y,
    /// fordi modellen kun ser en afkortet liste (step 83) og ikke kan skrive hundredvis af tal af.
    /// </summary>
    public const string ChartTaskMessage =
        "Fortsæt: brugeren har bedt om et diagram, og det vises kun, når du kalder show_chart. Har du ikke tallene endnu, så hent dem med funktionerne " +
        "først. Kald så show_chart nu med et rigtigt kald og ikke som tekst: tag tallene fra det forrige svar med from (funktionens navn) i stedet for " +
        "at skrive dem af. Sig først, at der er et diagram, når funktionen har svaret, og læs ikke tallene op.";

    // Step 95: »Her er diagrammet«, »diagrammet vises nu«, »jeg har lavet et diagram«, »jeg viser et søjlediagram« uden et kald af show_chart.
    // Selve ordet, også i sammensætninger som »søjlediagram« og »linjediagrammet« (»graf« alene, så »fotograf« ikke rammes).
    private const string ChartNoun = @"(?:(?:søjle|punkt|linje|linie|cirkel|stolpe|areal|spredning)s?)?(?:diagram|graf|kurve|plot|chart)\w*";

    private static readonly Regex ChartClaim = new(
        @"\b(?:her\s+er|nedenfor\s+er|ovenfor\s+er)\s+(?:et\s+|en\s+|dit\s+|din\s+|det\s+|den\s+)?(?:[\p{L}-]+\s+)?" + ChartNoun +
        @"|\b" + ChartNoun + @"\s+(?:er|bliver|blev)\s+(?:nu\s+)?(?:vist|lavet|oprettet|tegnet|klar)\b" +
        @"|\b" + ChartNoun + @"\s+vises\b" +
        @"|\bjeg\s+(?:har\s+(?:nu\s+|lige\s+)?(?:lavet|tegnet|vist|oprettet)|viser|laver|tegner)\s+(?:dig\s+)?(?:et\s+|en\s+|dit\s+|din\s+|det\s+|den\s+)?(?:[\p{L}-]+\s+)?" + ChartNoun,
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    /// <summary>
    /// Om teksten siger, at et diagram er vist eller vises nu (»her er diagrammet«, »jeg har lavet et diagram«), sætning for sætning og ikke i et
    /// spørgsmål (»Skal jeg lave et diagram?«). Samtalen bruger det kun, når brugeren har bedt om et diagram, og show_chart ikke er kaldt i svaret, så
    /// det er en påstand, der ikke passer (step 95).
    /// </summary>
    public static bool ClaimsChart(string roundText) =>
        SentenceSplit.Matches(roundText).Select(x => x.Value.Trim()).Any(x => x.Length > 0 && !x.EndsWith('?') && ChartClaim.IsMatch(x));

    /// <summary>
    /// Skubbet, når brugeren har bedt om et procesdiagram, og svaret ikke har kaldt show_diagram (step 98). Koden skrives i kaldet og ikke som tekst i svaret,
    /// og flere diagrammer er flere kald.
    /// </summary>
    public const string DiagramTaskMessage =
        "Fortsæt: brugeren har bedt om et procesdiagram, og det vises kun, når du kalder show_diagram. Kald show_diagram nu med et rigtigt kald og ikke som " +
        "tekst: skriv Mermaid-koden i code (første linje er slagsen, fx flowchart TD, så én node eller pil på hver linje, pile mellem alle trin og alle " +
        "tekster i dobbelte anførselstegn) og en kort title. Spørg ikke om titlen, data eller andet: tegn det, brugeren har skrevet eller forklaret, og find " +
        "selv på en kort titel. Skriv aldrig koden som tekst i svaret. Mangler du det, diagrammet skal vise (fx trinene i et dokument), så hent det " +
        "med funktionerne først. Skal der vises flere processer, så kald show_diagram én gang til hver. Sig først, at der er et diagram, når funktionen har " +
        "svaret, og læs hverken koden eller trinene op.";

    // Step 98: »Her er flowdiagrammet«, »diagrammet vises nu«, »jeg har tegnet processen som et diagram« uden et kald af show_diagram.
    private const string DiagramNoun = @"\p{L}*(?:diagram|flowchart|flow|mermaid)\w*";

    private static readonly Regex DiagramClaim = new(
        @"\b(?:her\s+er|nedenfor\s+er|ovenfor\s+er)\s+(?:et\s+|en\s+|dit\s+|din\s+|det\s+|den\s+)?(?:[\p{L}-]+\s+)?" + DiagramNoun +
        @"|\b" + DiagramNoun + @"\s+(?:er|bliver|blev)\s+(?:nu\s+)?(?:vist|lavet|oprettet|tegnet|klar)\b" +
        @"|\b" + DiagramNoun + @"\s+vises\b" +
        @"|\bjeg\s+(?:har\s+(?:nu\s+|lige\s+)?(?:lavet|tegnet|vist|oprettet|skitseret)|viser|laver|tegner)\s+(?:dig\s+)?(?:[\p{L}-]+\s+){0,4}" + DiagramNoun,
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    /// <summary>
    /// Om teksten siger, at et procesdiagram er vist eller vises nu (»her er flowdiagrammet«, »jeg har tegnet processen som et diagram«), sætning for
    /// sætning og ikke i et spørgsmål (»Skal jeg lave et diagram?«). Samtalen bruger det kun, når brugeren har bedt om et procesdiagram, og show_diagram
    /// ikke er kaldt i svaret, så det er en påstand, der ikke passer (step 98).
    /// </summary>
    public static bool ClaimsDiagram(string roundText) =>
        SentenceSplit.Matches(roundText).Select(x => x.Value.Trim()).Any(x => x.Length > 0 && !x.EndsWith('?') && DiagramClaim.IsMatch(x));

    private static readonly Regex DecimalNumber = new(@"\d+[.,]\d+", RegexOptions.Compiled);

    /// <summary>Så mange decimaltal kan en tekst have, og stadig være et spørgsmål til brugeren og ikke tallene som tekst.</summary>
    public const int MaxNumbersInQuestion = 8;

    /// <summary>
    /// Om teksten er et spørgsmål til brugeren, som får lov at stå (fx »Vil du have søjler eller en linje?« efter, at tallene er hentet, step 95): den ender med
    /// et spørgsmålstegn og har ikke selv tallene som tekst. Målingen i step 97 viste, at modellen kan skrive hele tabellen og slutte med et uvedkommende
    /// spørgsmål (»Skal jeg opsummere dataene på en anden måde?«), og så er det tallene som tekst og ikke et spørgsmål om formen.
    /// </summary>
    public static bool IsQuestionToUser(string text) =>
        text.TrimEnd().EndsWith('?') && DecimalNumber.Matches(text).Count < MaxNumbersInQuestion;

    /// <summary>Hvad modellen får at vide i et sidste kald uden funktioner, når den ikke selv gav et svar efter skubbene.</summary>
    public const string FinalAnswerMessage =
        "Skriv nu det endelige svar til brugeren kort ud fra resultaterne ovenfor. Kald ingen funktioner.";

    /// <summary>Det, brugeren ser, når modellen stadig påstår, at noget er gjort, efter at skubbene er brugt, uden at en funktion er kaldt.</summary>
    public const string NotDoneNote = "Det blev ikke gjort: funktionen blev ikke kørt. Prøv at spørge igen.";

    /// <summary>Det, brugeren ser, når modellen stadig er tom, efter at tilsynet har skubbet den.</summary>
    public const string NoAnswerNote = "Jeg fik ikke noget svar fra modellen. Prøv at spørge igen.";

    public const string NoAnswerAfterToolsNote = "Værktøjerne kørte, men jeg fik ikke noget svar fra modellen bagefter. Prøv at spørge igen.";

    // Selve kaldet som tekst: det, Gemma og andre skriver, når serverens skabelon ikke genkender kaldet (set i livetesten).
    private static readonly Regex TextCall = new(
        """(tool_calls?\b|tool_name\b|function_call\b|<call:|<tool_call|<execute_tool|<tool_code|<\|"\|>|"function"\s*:|"name"\s*:\s*"[A-Za-z_]+"\s*,\s*"(arguments|args|parameters)"|\b[a-z][a-z0-9_]*\{\s*[A-Za-z_]+\s*:)""",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    // Assistenten siger, at noget er gjort ("jeg har oprettet", "påmindelsen er oprettet"). Et passiv om andet end assistentens egne ting ("Mødet med Søren er flyttet") og "Jeg har noteret mig" rammes ikke.
    private static readonly Regex DoneClaim = new(
        @"\b(?:(?:jeg\s+(?:har|har\s+nu|har\s+lige)|har\s+jeg)\s+(?:nu\s+|lige\s+)?(?:oprettet|gemt|sendt|slettet|booket|tilføjet|flyttet|aflyst)|(?:påmindelsen|aftalen|mailen|beskeden|opgaven|notatet|mødet i kalenderen)\s+(?:er|bliver)\s+(?:nu\s+)?(?:oprettet|gemt|sendt|slettet|booket|tilføjet|flyttet|aflyst)|(?:jeg\s+(?:har|har\s+nu)|har\s+jeg)\s+sat\s+(?:en|din|dit|et)\s+(?:påmindelse|aftale|alarm))\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    // Step 65: i en opgave om at gemme sagde gemma4:e4b-it-qat »Dokumenthotel/Noter/Næste møde med Peter Hansen.md er gemt.« uden at kalde en funktion.
    // DoneClaim kender kun assistentens egne ting (påmindelsen, aftalen …), så et dokument, en fil eller en sti, der »er gemt«, kom igennem.
    private static readonly Regex SavedClaim = new(
        @"\b(?:er|bliver|blev)\s+(?:nu\s+)?(?:gemt|oprettet)\b|\b(?:jeg\s+har|har\s+jeg)\s+(?:nu\s+|lige\s+)?(?:gemt|oprettet)\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    /// <summary>
    /// Om teksten siger, at noget er gemt eller oprettet (»… er gemt«, »filen er oprettet«, »jeg har gemt den«). Samtalen bruger det kun i en opgave om
    /// at gemme, hvor intet er gemt i svaret, så det er en påstand, der ikke passer (step 65). »er ikke gemt« og »skal jeg gemme den?« tæller ikke.
    /// </summary>
    public static bool ClaimsSaved(string roundText) => SavedClaim.IsMatch(roundText);

    // Step 65: i en oplæsningsopgave sagde gemma4:e4b-it-qat »Jeg starter oplæsningen af opskriften på rabarber tærte for dig.« og »Læs projekt planen
    // for kunde portalen højt er startet.« uden at kalde read_document_aloud.
    private static readonly Regex ReadingClaim = new(
        @"\b(?:er|bliver|blev)\s+(?:nu\s+)?(?:startet|begyndt|sat\s+i\s+gang|i\s+gang)\b|\b(?:jeg\s+(?:starter|begynder|har\s+startet|har\s+sat\s+gang\s+i)|lad\s+mig\s+(?:starte|begynde))\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    /// <summary>
    /// Om teksten siger, at en oplæsning er startet eller starter nu (»oplæsningen er startet«, »jeg starter oplæsningen«). Samtalen bruger det kun i en
    /// oplæsningsopgave uden et kald af read_document_aloud, så det er en påstand, der ikke passer (step 65). »er ikke startet« og spørgsmål tæller ikke.
    /// </summary>
    public static bool ClaimsReadingAloud(string roundText) => ReadingClaim.IsMatch(roundText);

    // Assistenten siger, at den vil, skal eller kan gøre noget med et værktøj ("jeg henter", "jeg skal læse", "lad mig", "jeg kan beregne det"),
    // men ikke "jeg vil gerne hjælpe", "jeg kan se" eller "jeg kan hjælpe".
    private static readonly Regex Announcement = new(
        @"\b(?:(?:jeg|lad mig)\s+(?:lige\s+|nu\s+|så\s+)?(?:skal|vil(?!\s+gerne)|henter|læser|søger|slår|finder|beregner|regner|undersøger|tjekker|kigger|bruger|prøver|forsøger|starter|kalder)|lad mig\s+(?:lige\s+)?(?:regne|beregne|læse|finde|hente|søge|slå|tjekke|undersøge|kigge|prøve)|\bbrug af\b|jeg\s+kan\s+(?:selv\s+|godt\s+|lige\s+)?(?:beregne|regne|finde|læse|hente|søge|slå|tjekke|undersøge|kigge))\b|\bet øjeblik\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    /// <summary>
    /// Den skjulte besked til modellen, eller null, når runden er et færdigt svar. calledAnyTool er, om svaret allerede har kaldt et værktøj,
    /// og called er funktionerne, der er kaldt. En lang tekst er et svar og ikke en indledning.
    /// </summary>
    public static string? NudgeFor(string roundText, bool calledAnyTool, IReadOnlyCollection<Offered> offered, IReadOnlyCollection<string> called) =>
        Check(roundText, offered, called) switch
        {
            null => null,
            Reason.Empty => calledAnyTool ? AfterResultsMessage : NoAnswerMessage,
            Reason.Announces or Reason.MentionsTool or Reason.TextCall or Reason.ClaimsDone => NotCalledMessage,
            _ => null
        };

    /// <summary>
    /// Vurderingen sagde work, og runden har ikke kaldt noget: er teksten et svar, der skulle have brugt en funktion? Vurderingen har allerede afgjort,
    /// at opgaven ikke mangler noget, kun brugeren kan give, så et spørgsmål er også en runde uden kald (målingen i step 40: gemma4:e4b-it-qat spurgte
    /// »Hvem er [navnet] i familien?« i stedet for at slå hende op). Skubbet beder modellen om kun at spørge om det, ingen funktion kan finde.
    /// </summary>
    public static bool NeedsCall(string roundText) => roundText.Trim().Length > 0;

    public static Reason? Check(string roundText, IReadOnlyCollection<Offered> offered, IReadOnlyCollection<string> called)
    {
        var text = roundText.Trim();
        if (text.Length == 0)
        {
            return Reason.Empty;
        }

        if (TextCall.IsMatch(text))
        {
            return Reason.TextCall;
        }

        // En lang tekst er et svar. En indledning er kort.
        if (text.Length > 600)
        {
            return null;
        }

        if (WritesOfferedCall(text, offered))
        {
            return Reason.TextCall;
        }

        if (MentionsUncalledTool(text, offered, called))
        {
            return Reason.MentionsTool;
        }

        if (called.Count == 0 && DoneClaim.IsMatch(text))
        {
            return Reason.ClaimsDone;
        }

        return Announcement.IsMatch(text) ? Reason.Announces : null;
    }

    // Et visningsnavn kan være et almindeligt ord ("Familie", "Mail"), så det tæller kun sammen med et ord om værktøjer eller et kald.
    private static readonly Regex ToolWord = new(@"\b(?:værktøj\w*|funktion\w*|brug af|bruger|brug|kalder|kald\w*)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static bool MentionsUncalledTool(string text, IReadOnlyCollection<Offered> offered, IReadOnlyCollection<string> called)
    {
        var calledDisplays = offered.Where(x => called.Contains(x.Function)).Select(x => x.DisplayName).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var tool in offered)
        {
            if (called.Contains(tool.Function))
            {
                continue;
            }

            if (Mentions(text, tool.Function) ||
                (tool.DisplayName.Length >= 5 && !calledDisplays.Contains(tool.DisplayName) && ToolWord.IsMatch(text) && Mentions(text, tool.DisplayName)))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// En af de tilbudte funktioner skrevet som et kald i Python eller JavaScript (<c>read_document_aloud(path="…", skip=[])</c>), som gemma4:e4b-it-qat
    /// skrev efter et skub i målingen i step 65. Kun funktionernes egne navne, så almindelig kode i et svar ikke tæller.
    /// </summary>
    private static bool WritesOfferedCall(string text, IReadOnlyCollection<Offered> offered) =>
        offered.Any(x => x.Function.Length > 0 &&
                         Regex.IsMatch(text, $@"(?<![\p{{L}}\p{{N}}_]){Regex.Escape(x.Function)}\s*\(", RegexOptions.IgnoreCase));

    private static bool Mentions(string text, string name) =>
        name.Length > 0 && Regex.IsMatch(text, $@"(?<![\p{{L}}\p{{N}}_]){Regex.Escape(name)}(?![\p{{L}}\p{{N}}_])", RegexOptions.IgnoreCase);
}
