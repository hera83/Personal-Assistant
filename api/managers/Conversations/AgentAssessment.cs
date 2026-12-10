using System.Text.Json;
using System.Text.RegularExpressions;

namespace api.Managers.Conversations;

/// <summary>Hvad assistenten gør ved en besked (step 40).</summary>
public enum AgentRoute
{
    /// <summary>Svar direkte uden værktøjer. Svaret streames.</summary>
    Answer,

    /// <summary>Stil brugeren et spørgsmål, fordi opgaven mangler en oplysning, som kun brugeren kan give.</summary>
    Ask,

    /// <summary>Arbejd med værktøjer (stille), og svar til sidst.</summary>
    Work
}

/// <summary>
/// Vurderingen af en besked (step 40): instruktionen til modellen, skemaet for svaret og læsningen af svaret. Modellen får samtalen og de samme
/// værktøjer som til svaret (så serveren kan genbruge begyndelsen af prompten, step 24) og svarer med JSON. Alt, der ikke kan læses, giver Work,
/// som er det, assistenten gjorde før. Ren hjælper uden afhængigheder.
/// </summary>
public static class AgentAssessment
{
    /// <summary>Resultatet. Understood er false, når svaret ikke kunne læses, og Route så er Work (fail-open).</summary>
    public sealed record Result(AgentRoute Route, string Question, bool Understood);

    public static readonly Result Fallback = new(AgentRoute.Work, string.Empty, false);

    /// <summary>
    /// Instruktionen, der lægges til brugerens nyeste besked (skjult, gemmes aldrig). Eksemplerne er dem, målingerne (step 38 og 40) viste, at små
    /// modeller tager fejl af: kalenderen og påmindelser opdigtes uden værktøjer, en periode eller et tidspunkt gættes, i stedet for at brugeren
    /// spørges, og et id, som en funktion kan finde, bliver et spørgsmål til brugeren. Step 79: personregistret står blandt det, der kræver funktioner,
    /// fordi »gem det på hende« ellers kunne blive et svar uden et kald.
    /// </summary>
    public const string Instruction =
        "Vurdér brugerens seneste besked, før du svarer. Svar kun med JSON: {\"route\":\"answer\",\"question\":\"\"}, {\"route\":\"work\",\"question\":\"\"} eller " +
        "{\"route\":\"ask\",\"question\":\"…\"}.\n" +
        "- answer: du kan svare direkte uden funktioner: samtale, hilsner, forklaringer, tekster, udkast, oversættelser, råd og almen viden, eller noget, " +
        "der allerede står i samtalen. Fx »Hvordan har du det?«, »Hvad er forskellen på TCP og UDP?«, »Skriv en besked til min chef«.\n" +
        "- work: du skal bruge funktioner for at svare eller for at gøre det, brugeren beder om: dato, ugedag og dage til noget, regning og procenter, " +
        "kalender og aftaler, påmindelser (også »opret en påmindelse«), mails, dokumenter og mapper (også at finde et dokument ud fra navnet, at læse det " +
        "op og at gemme noget, du selv skriver), hukommelse og tidligere samtaler, personregistret (også at gemme, rette eller slå noget op om en " +
        "person, fx »gem at min datter går til håndbold« og »gem hendes id«), diagrammer og grafer over tal (»vis det som et diagram«), procesdiagrammer (»tegn processen som et flow«, »lav et diagram over hvordan man …«, »visualisér trinene«), nettet og links og " +
        "alt fra de eksterne funktioner (fx smart home, sundhedsdata og regnskab). Du har ikke set kalenderen, mailen eller dataene, så du må aldrig gætte " +
        "dem og aldrig skrive, at noget er gjort. Fx »Hvad er klokken?«, »Opret en påmindelse i morgen kl. 9«, »Hvad talte vi om sidst?«, " +
        "»Hvad er 17 % af 2340?«. Svarer brugeren på dit eget spørgsmål, så fortsætter du opgaven: work. Beder brugeren om de samme data for en " +
        "anden periode, dag eller person, end en funktion gav (fx »Og hvad med i går?« efter tal for den sidste uge), så har du dem ikke: work.\n" +
        "- ask: opgaven mangler en oplysning, som kun brugeren kan give, og som ikke står i samtalen: en periode, et tidspunkt, en titel, en modtager eller et " +
        "valg. Statistik, rapporter og oversigter over en periode kræver altid, at perioden står i beskeden eller samtalen. Gør den ikke det, så spørg om " +
        "den, også selv om en funktion har en standardperiode. Skriv ét kort spørgsmål på dansk i question. Fx »Giv mig statistik på mit " +
        "skridttal« → »Hvilken periode vil du se?«, »Lav en aftale i morgen« → »Hvad skal aftalen hedde, og hvornår?«. Spørg aldrig om id'er, om hvem " +
        "nogen er, om hvor et dokument ligger, hvad det hedder, eller hvilken mappe der menes, eller om noget andet, du selv kan finde med en funktion, " +
        "og spørg aldrig om lov. Spørg heller aldrig om indholdet af noget, du selv skal skrive og gemme. Står oplysningen allerede i samtalen, er det work.\n" +
        "Er du i tvivl mellem answer og work, så vælg work. question er tom, når route ikke er ask.";

    /// <summary>JSON-skemaet, Ollama tvinger svaret til (format). Andre servere får kun instruktionen.</summary>
    public static readonly JsonElement Schema = JsonDocument.Parse("""
        {
          "type": "object",
          "properties": {
            "route": { "type": "string", "enum": ["answer", "ask", "work"] },
            "question": { "type": "string", "maxLength": 200 }
          },
          "required": ["route"]
        }
        """).RootElement.Clone();

    // Et afbrudt svar (modellen nåede grænsen for tokens midt i question) har stadig sin rute. gemma4:e4b-it-qat skrev en gang et helt svar i question.
    private static readonly Regex PartialRoute = new(@"""route""\s*:\s*""(answer|work)""", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    // gemma4:e4b-it-qat spurgte i step 40-målingen »Hvad er [navnets] ID i din familie?« (navnet er fjernet her) og »Vil du have mig til at tjekke din kalender?« i stedet for at slå op.
    private static readonly Regex LooksUpOrAsksPermission = new(
        @"\bid\b|\bid['’]?(?:et|er|erne)\b|(?-i:\b[Hh]vem er [A-ZÆØÅ])|\bvil du have\b.{0,20}\bat jeg\b|\bvil du have mig til\b|\bmå jeg\b|\bskal jeg (?:tjekke|søge|slå|læse|finde|hente|kigge)\b" +
        // Step 64: målingen 2026-12-05 gav »Hvor har du opskriften på rabarber tærte gemt?«. Et dokuments plads, navn og mappe finder funktionerne.
        @"|\bhvor (?:har|ligger|er|finder)\b.{0,60}\b(?:gemt|lagt|placeret|dokument\w*|fil(?:en|er|erne)?|mappe\w*)\b|\bhvor ligger\b" +
        @"|\bhvor (?:skal|vil)\b.{0,40}\b(?:gemme|gemmes|gemt|ligge|lægge)\b" +
        @"|\bhvilk(?:en|et|e) (?:mappe|dokument|fil)\w*\b|\bhvad hedder (?:dokumentet|filen|mappen)\b",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    /// <summary>Så lang kan en opfølgning om en anden periode være. En længere besked er en ny opgave, som vurderingen afgør.</summary>
    public const int MaxFollowUpChars = 160;

    // Step 86: en anden periode, dag eller person end den, en funktion lige har givet data for (»Hvordan har det været det sidste døgn?«, »Og i går?«,
    // »Hvad med Oliver?«). Ordene om tid står alene eller efter sidste, seneste, forrige, hele, denne eller næste.
    private static readonly Regex OtherPeriodOrPerson = new(
        @"\bhvad med\b|\bi (?:går|forgårs|dag|nat|morges|aftes|formiddags?|eftermiddags?|weekenden)\b" +
        @"|\b(?:sidste|seneste|forrige|hele|denne|dette|næste)\s+(?:\d+\s+)?(?:døgn(?:et)?|dag(?:en|e)?|uge[nr]?|måned(?:en|er)?|år(?:et)?|time[nr]?|nat(?:ten)?|nætter|weekend(?:en)?|perioden?|måling(?:en|er)?|tid(?:en)?)\b" +
        @"|\bdøgnet\b|\b\d+\s+(?:timer|dage|døgn|uger|måneder)\b",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    /// <summary>
    /// Om en kort besked beder om data for en anden periode, dag eller person (step 86). Kombineret med et forrige svar, der hentede data med en funktion,
    /// er beskeden arbejde uden en vurdering: målingen (step 84-86, `gemma4:e4b-it-qat`) vurderede »Hvordan har det været det sidste døgn?« efter
    /// det nuværende blodsukker som answer i 3 af 3 forsøg trods instruktionens eksempel, og svaret uden funktioner var »Jeg kan kun se det aktuelle
    /// blodsukkerniveau« eller en opdigtet tabel.
    /// </summary>
    public static bool AsksForOtherPeriodOrPerson(string text) =>
        text.Trim().Length is > 0 and <= MaxFollowUpChars && OtherPeriodOrPerson.IsMatch(text);

    private static Result Partial(string text) =>
        PartialRoute.Match(text) is { Success: true } match
            ? new Result(match.Groups[1].Value.Equals("answer", StringComparison.OrdinalIgnoreCase) ? AgentRoute.Answer : AgentRoute.Work, string.Empty, true)
            : Fallback;

    /// <summary>
    /// Læser modellens svar. Tekst omkring JSON'en (kodehegn, en indledning) overses. Ukendt rute, ask uden et spørgsmål og alt, der ikke er JSON,
    /// giver Fallback. Et afbrudt svar med answer eller work læses alligevel.
    /// </summary>
    public static Result Parse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return Fallback;
        }

        var start = text.IndexOf('{');
        var end = text.LastIndexOf('}');
        if (start < 0 || end < start)
        {
            return Partial(text);
        }

        try
        {
            using var document = JsonDocument.Parse(text[start..(end + 1)]);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return Fallback;
            }

            var route = root.TryGetProperty("route", out var routeValue) && routeValue.ValueKind == JsonValueKind.String
                ? routeValue.GetString()?.Trim().ToLowerInvariant()
                : null;
            var question = root.TryGetProperty("question", out var questionValue) && questionValue.ValueKind == JsonValueKind.String
                ? questionValue.GetString()?.Trim() ?? string.Empty
                : string.Empty;

            return route switch
            {
                "answer" => new Result(AgentRoute.Answer, string.Empty, true),
                "work" => new Result(AgentRoute.Work, string.Empty, true),
                // Et spørgsmål om et id, om hvem en person er eller om lov er ikke noget, kun brugeren ved: en funktion kan finde det, så opgaven er work.
                "ask" when question.Length > 0 => LooksUpOrAsksPermission.IsMatch(question)
                    ? new Result(AgentRoute.Work, string.Empty, true)
                    : new Result(AgentRoute.Ask, question, true),
                _ => Fallback
            };
        }
        catch (JsonException)
        {
            return Partial(text);
        }
    }
}
