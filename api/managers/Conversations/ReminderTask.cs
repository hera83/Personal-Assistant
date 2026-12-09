using System.Text.Json;
using System.Text.RegularExpressions;
using api.Infrastructure.AiAdapters.Dtos;
using api.Tools.ReminderCreating;

namespace api.Managers.Conversations;

/// <summary>
/// Beder beskeden om en rigtig påmindelse (step 93)? »Husk mig på at ringe til tandlægen kl. 15«, »mind mig om det om en time« og »påmind mig i morgen
/// kl. 9« skal blive til create_reminder, så brugeren får en notifikation og en push, og ikke til remember, som kun gemmer det i hukommelsen. Brugeren
/// oplevede, at påmindelsen endte i hukommelsen: remember er med i kernen af funktionerne og passer på ordet »husk«, mens create_reminder kun kom med,
/// når beskeden indeholdt et ord fra dens navn.
/// <list type="bullet">
/// <item>En påmindelse er en skriveopgave (WriteTask.Reminder): den springer vurderingen over, går direkte til arbejde med skubbet, får en påstand om,
/// at den er oprettet, uden kaldet skubbet, og har en sidste udvej, hvor modellen skriver argumenterne som JSON.</item>
/// <item>Disse sætninger er altid en påmindelse: »husk mig på«, »mind mig om«, »påmind mig«, »remind me«, »opret/lav/sæt en påmindelse«, »send mig en
/// påmindelse« og »have en påmindelse«. Har beskeden og samtalen ikke et tidspunkt, er svaret det faste spørgsmål <see cref="TimeQuestion"/> uden et kald til
/// modellen (step 94, målingen: den lille model skrev »oprettet« uden at kalde funktionen), og svaret på det (»i morgen kl. 17«) bliver sammen med den
/// oprindelige besked opgaven (<see cref="AnswerTo"/>).</item>
/// <item>»Husk at …« er kun en påmindelse med et tidspunkt (»husk at ringe til mor kl. 15«, »husk at tage medicinen i morgen«), og »giv mig besked
/// …« også. »Husk at Sofie er allergisk« er hukommelsen, som før.</item>
/// <item>Et spørgsmål (»Hvad har du husket?«, »Har jeg en påmindelse?«), en oplæsning, en sletning, en besked om kalenderen og en afvisning (»lav ikke en
/// påmindelse«) er ikke en opgave.</item>
/// </list>
/// Ren hjælper uden afhængigheder.
/// </summary>
public static partial class ReminderTask
{
    /// <summary>Hvor meget modellen må skrive i det skjulte kald. Én kort sætning og et tidspunkt.</summary>
    public const int MaxTokens = 256;

    /// <summary>Længere beskeder er ikke en kort bøn om en påmindelse.</summary>
    private const int MaxMessageChars = 600;

    /// <summary>Den skjulte instruktion, når modellen ikke har oprettet påmindelsen efter skubbene. Gemmes og vises aldrig.</summary>
    public const string Instruction =
        "Skriv nu den påmindelse, brugeren bad om: text (hvad brugeren skal minde om, som én kort sætning i brugerens ord, uden »husk mig på« og »mind " +
        "mig om«) og tidspunktet som enten inMinutes (hele minutter fra nu, fx 120 for »om to timer«) eller dueAt (kun klokkeslættet som 15:00, når " +
        "brugeren siger et klokkeslæt i dag eller i morgen og det næste gang uret viser det er meningen, ugedagen og klokkeslættet som »mandag 08:00« for " +
        "»hver mandag kl. 8«, ellers dansk tid som YYYY-MM-DDTHH:mm ud fra dato og klokkeslæt i beskeden før brugerens besked). Er påmindelsen gentaget, " +
        "så skriv recurrence: daily, weekly eller monthly, og dueAt er altid det første tidspunkt. Svar kun med JSON.";

    public static readonly JsonElement Schema = JsonDocument.Parse("""
        {
          "type": "object",
          "properties": {
            "text": { "type": "string" },
            "inMinutes": { "type": "integer" },
            "dueAt": { "type": "string" },
            "recurrence": { "type": "string" }
          },
          "required": ["text"]
        }
        """).RootElement.Clone();

    /// <summary>Opgaven til beskeden, eller null, når den ikke beder om en påmindelse, eller create_reminder ikke er tilgængelig (available: funktionernes navne).</summary>
    public static WriteTask? For(string? text, IReadOnlyCollection<string> available) =>
        Detect(text) && available.Contains(ReminderCreatingTool.FunctionName)
            ? WriteTask.Reminder with { Parse = x => TryParse(x, ReminderCreatingTool.FunctionName, text) }
            : null;

    /// <summary>Det faste spørgsmål, når brugeren beder om en påmindelse uden et tidspunkt (<see cref="NeedsTime"/>). Svaret på det læses af <see cref="AnswerTo"/>.</summary>
    public const string TimeQuestion = "Hvornår skal jeg minde dig om det?";

    /// <summary>
    /// Om beskeden beder om en påmindelse, men hverken den eller det, der er sagt lige før (context: brugerens forrige beskeder og assistentens forrige
    /// svar), har et tidspunkt. Så er svaret <see cref="TimeQuestion"/>. Målingen i step 94: »Husk mig på at købe mælk.« gav »Det blev ikke gjort:
    /// funktionen blev ikke kørt.« og et svar på spørgsmålet gav »Påmindelse om at købe mælk er oprettet …« uden et kald.
    /// </summary>
    public static bool NeedsTime(string? text, IEnumerable<string?> context) =>
        Detect(text) && !HasTime(text!) && !context.Any(x => !string.IsNullOrWhiteSpace(x) && HasTime(x));

    /// <summary>
    /// Svaret på <see cref="TimeQuestion"/> (previousAssistant er spørgsmålet, previousUser den oprindelige besked): den oprindelige besked og svaret
    /// sat sammen som én besked, så påmindelsen er en opgave. Kun et kort svar med et tidspunkt (»i morgen kl. 17«, »om en time«, »17«), ikke en
    /// afvisning eller et spørgsmål. Ellers null.
    /// </summary>
    public static string? AnswerTo(string? previousAssistant, string? previousUser, string? text)
    {
        var answer = text?.Trim();
        if (previousAssistant is null || previousUser is null || string.IsNullOrEmpty(answer) || answer.Length > 100 ||
            !previousAssistant.Trim().Equals(TimeQuestion, StringComparison.OrdinalIgnoreCase) || !Detect(previousUser) ||
            answer.EndsWith('?') || Refusal().IsMatch(answer) || !(HasTime(answer) || BareClock().IsMatch(answer)))
        {
            return null;
        }

        return $"{previousUser.Trim()} {answer}";
    }

    /// <summary>Om beskeden beder om en påmindelse (se klassen).</summary>
    public static bool Detect(string? text)
    {
        if (string.IsNullOrWhiteSpace(text) || text.Length > MaxMessageChars || ProjectBriefTask.IsQuestionOrReadAloud(text) ||
            Refusal().IsMatch(text) || Calendar().IsMatch(text) || Removal().IsMatch(text))
        {
            return false;
        }

        return Asks().IsMatch(text) || RememberTo().IsMatch(text) && HasConcreteTime(text) || GiveNotice().IsMatch(text) && HasTime(text);
    }

    /// <summary>Om beskeden siger et klokkeslæt, et stykke tid eller en dag (»kl. 15«, »om en time«, »i morgen«, »på mandag«).</summary>
    public static bool HasTime(string text) => HasConcreteTime(text) || Weekday().IsMatch(text) || DateWords().IsMatch(text);

    /// <summary>Om beskeden siger et klokkeslæt, et stykke tid eller i dag, i morgen eller i aften.</summary>
    public static bool HasConcreteTime(string text) => ClockTime().IsMatch(text) || Duration().IsMatch(text) || Day().IsMatch(text);

    /// <summary>
    /// Kaldet af function (create_reminder) med teksten og tidspunktet fra svaret (også i en kodeblok), ellers null. Tidspunktet er inMinutes (mindst 1)
    /// eller dueAt (ikke tomt). Står begge der, bruges inMinutes, fordi en lille model kan skrive 0 eller en tom tekst i det andet felt, og værktøjet
    /// afviser begge dele.
    /// </summary>
    public static AiToolCallDto? TryParse(string text, string function, string? request = null)
    {
        if (DocumentDraft.ParseObject(text) is not { } root ||
            !root.TryGetProperty("text", out var textElement) || textElement.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        var reminderText = textElement.GetString()?.Trim();
        if (string.IsNullOrWhiteSpace(reminderText))
        {
            return null;
        }

        var recurrence = root.TryGetProperty("recurrence", out var recurrenceElement) && recurrenceElement.ValueKind == JsonValueKind.String
            ? recurrenceElement.GetString()?.Trim().ToLowerInvariant()
            : null;
        recurrence = recurrence is "daily" or "weekly" or "monthly" ? recurrence : null;

        if (root.TryGetProperty("inMinutes", out var minutesElement) && minutesElement.ValueKind == JsonValueKind.Number &&
            minutesElement.TryGetInt32(out var minutes) && minutes >= 1)
        {
            return DocumentDraft.Call(function, new { text = reminderText, inMinutes = minutes, recurrence });
        }

        var dueAt = root.TryGetProperty("dueAt", out var dueElement) && dueElement.ValueKind == JsonValueKind.String ? dueElement.GetString()?.Trim() : null;
        if (!string.IsNullOrEmpty(dueAt))
        {
            return DocumentDraft.Call(function, new { text = reminderText, dueAt, recurrence });
        }

        // Modellen skrev kun teksten (og evt. gentagelsen): tidspunktet er det, brugeren sagde, når beskeden kun siger ét (målingen i step 94).
        return TimeFromRequest(request) switch
        {
            { InMinutes: { } fromRequestMinutes } => DocumentDraft.Call(function, new { text = reminderText, inMinutes = fromRequestMinutes, recurrence }),
            { DueAt: { } fromRequestDue } => DocumentDraft.Call(function, new { text = reminderText, dueAt = fromRequestDue, recurrence }),
            _ => null
        };
    }

    /// <summary>
    /// Tidspunktet, når beskeden siger præcis ét: et stykke tid (inMinutes), ugedagen og klokkeslættet (»mandag 08:00«, når den siger én ugedag og ét
    /// klokkeslæt) eller kun klokkeslættet (»15:00«, når den ingen dag siger). Ellers ingen af delene, fx »i morgen kl. 9«, som kræver en dato.
    /// </summary>
    public static (int? InMinutes, string? DueAt) TimeFromRequest(string? request)
    {
        if (string.IsNullOrWhiteSpace(request))
        {
            return (null, null);
        }

        if (DurationMinutes(request) is { } minutes)
        {
            return (minutes, null);
        }

        var rest = StatedClocks().Replace(request, " ");
        if (SingleClock(request) is not var (hour, minute) || Offset().IsMatch(rest) || Day().IsMatch(rest) || DateWords().IsMatch(rest) ||
            ExplicitDay().IsMatch(rest) || Duration().IsMatch(rest))
        {
            return (null, null);
        }

        var weekdays = Weekday().Matches(rest).Select(x => x.Value.ToLowerInvariant()).Distinct().ToList();
        return weekdays.Count switch
        {
            0 => (null, $"{hour:00}:{minute:00}"),
            1 when WeekdayName().IsMatch(weekdays[0]) => (null, $"{weekdays[0]} {hour:00}:{minute:00}"),
            _ => (null, null)
        };
    }

    /// <summary>Det ene klokkeslæt, beskeden siger (»kl. 7« er 19:00 med »i aften«), eller null, når den siger ingen eller flere.</summary>
    private static (int Hour, int Minute)? SingleClock(string request)
    {
        var stated = StatedClocks().Matches(request)
            .Select(x => (Hour: int.Parse(x.Groups["h"].Value, System.Globalization.CultureInfo.InvariantCulture),
                Minute: x.Groups["m"].Success ? int.Parse(x.Groups["m"].Value, System.Globalization.CultureInfo.InvariantCulture) : 0))
            .Where(x => x.Hour <= 23 && x.Minute <= 59)
            .Distinct()
            .ToList();
        if (stated.Count != 1)
        {
            return null;
        }

        var (hour, minute) = stated[0];
        return hour is >= 1 and <= 11 && Afternoon().IsMatch(request) ? (hour + 12, minute) : (hour, minute);
    }

    /// <summary>
    /// Rettelsen af et kald af create_reminder, før det køres (step 94, kaldt for modellens egne kald og det skjulte): beskeden (request) siger tiden, og
    /// den lille model regnede den forkert ud. Siger beskeden præcis ét stykke tid (»om en time«, »om 20 minutter«, »om et kvarter«), og ikke også et
    /// klokkeslæt, er kaldet inMinutes med det antal minutter (målingen: »om en time« blev »2026-12-10T14:59«, dagen efter). Ellers får dueAt brugerens
    /// klokkeslæt, se <see cref="AgreeWithClock"/>. Alt andet er uændret.
    /// </summary>
    public static JsonElement CorrectArguments(JsonElement arguments, string? request)
    {
        if (string.IsNullOrWhiteSpace(request) || arguments.ValueKind != JsonValueKind.Object ||
            !arguments.TryGetProperty("text", out var textElement) || textElement.ValueKind != JsonValueKind.String)
        {
            return arguments;
        }

        var recurrence = arguments.TryGetProperty("recurrence", out var recurrenceElement) && recurrenceElement.ValueKind == JsonValueKind.String
            ? recurrenceElement.GetString()
            : null;
        var dueAt = arguments.TryGetProperty("dueAt", out var dueElement) && dueElement.ValueKind == JsonValueKind.String ? dueElement.GetString() : null;
        var givenMinutes = arguments.TryGetProperty("inMinutes", out var minutesElement) && minutesElement.ValueKind == JsonValueKind.Number &&
                           minutesElement.TryGetInt32(out var number) && number != 0
            ? number
            : (int?)null;

        // Modellen kaldte uden tidspunkt (målingen: »hver mandag kl. 8« gav kun text og recurrence, og kaldet blev afvist): har beskeden præcis ét, er det det.
        if (givenMinutes is null && string.IsNullOrWhiteSpace(dueAt))
        {
            return TimeFromRequest(request) switch
            {
                { InMinutes: { } fromRequestMinutes } => JsonSerializer.SerializeToElement(new { text = textElement.GetString(), inMinutes = fromRequestMinutes, recurrence }),
                { DueAt: { } fromRequestDue } => JsonSerializer.SerializeToElement(new { text = textElement.GetString(), dueAt = fromRequestDue, recurrence }),
                _ => arguments
            };
        }

        if (DurationMinutes(request) is { } minutes && (givenMinutes is not null || !string.IsNullOrWhiteSpace(dueAt)))
        {
            return givenMinutes == minutes && string.IsNullOrWhiteSpace(dueAt)
                ? arguments
                : JsonSerializer.SerializeToElement(new { text = textElement.GetString(), inMinutes = minutes, recurrence });
        }

        if (!string.IsNullOrWhiteSpace(dueAt) && givenMinutes is null &&
            ClockOnlyWhenNoDay(request, WeekdayWins(request, AgreeWithClock(request, dueAt))) is var corrected && corrected != dueAt)
        {
            return JsonSerializer.SerializeToElement(new { text = textElement.GetString(), dueAt = corrected, recurrence });
        }

        return arguments;
    }

    /// <summary>
    /// Siger beskeden én ugedag og ét klokkeslæt og ellers ingen dato (»fredag kl. 8«), og er dueAt en dato på en anden ugedag, er dueAt ugedagen og
    /// klokkeslættet (»fredag 08:00«), som funktionen regner til næste gang. Målingen i step 94: »fredag kl. 8« blev skrevet som tirsdag den 15. december.
    /// En dato på den rigtige ugedag bliver stående.
    /// </summary>
    private static string WeekdayWins(string request, string dueAt)
    {
        if (TimeFromRequest(request).DueAt is not { } wanted || wanted.Split(' ') is not [var weekday, _] || !char.IsLetter(weekday[0]) ||
            !DateOnly.TryParse(dueAt.AsSpan(0, Math.Min(10, dueAt.Length)), System.Globalization.CultureInfo.InvariantCulture, out var date) ||
            !Regex.IsMatch(dueAt, @"^\d{4}-\d{2}-\d{2}[T ]\d{1,2}[:.]\d{2}", RegexOptions.CultureInvariant))
        {
            return dueAt;
        }

        var day = weekday switch
        {
            "mandag" => DayOfWeek.Monday,
            "tirsdag" => DayOfWeek.Tuesday,
            "onsdag" => DayOfWeek.Wednesday,
            "torsdag" => DayOfWeek.Thursday,
            "fredag" => DayOfWeek.Friday,
            "lørdag" => DayOfWeek.Saturday,
            _ => DayOfWeek.Sunday
        };
        return date.DayOfWeek == day ? dueAt : wanted;
    }

    /// <summary>
    /// Siger beskeden kun et klokkeslæt og ingen dag, dato, ugedag eller stykke tid (»ring til Line kl. 15«), er det næste gang, uret viser det, og dueAt er kun
    /// klokkeslættet (»15:00«), som funktionen selv regner til i dag eller i morgen. Modellen skrev selv dagens dato, også efter klokken 15, og påmindelsen
    /// blev afvist som passeret (målingen i step 94, »hente Oliver kl. 15« kl. 15.07). Alt andet er uændret.
    /// </summary>
    private static string ClockOnlyWhenNoDay(string request, string dueAt)
    {
        if (DueClock().Match(dueAt.Trim()) is not { Success: true } due || due.Groups["prefix"].Value.Length == 0 || !char.IsDigit(due.Groups["prefix"].Value[0]))
        {
            return dueAt;
        }

        var rest = StatedClocks().Replace(request, " ");
        if (StatedClocks().Matches(request).Select(x => (x.Groups["h"].Value, x.Groups["m"].Success ? x.Groups["m"].Value : "00")).Distinct().Count() != 1 ||
            Duration().IsMatch(rest) || Offset().IsMatch(rest) || Day().IsMatch(rest) || Weekday().IsMatch(rest) || DateWords().IsMatch(rest) || ExplicitDay().IsMatch(rest))
        {
            return dueAt;
        }

        return $"{int.Parse(due.Groups["h"].Value, System.Globalization.CultureInfo.InvariantCulture):00}:{due.Groups["m"].Value}";
    }

    /// <summary>
    /// Antal minutter, når beskeden siger præcis ét stykke tid i minutter, timer eller kvarter (»om en time«, »om 20 minutter«, »om halvanden time«, »om en
    /// halv time«, »om tre kvarter«) og ikke et klokkeslæt, en ugedag eller en dato. Dage og uger regnes ikke: de afhænger af klokkeslættet. Ellers null.
    /// </summary>
    public static int? DurationMinutes(string? request)
    {
        if (string.IsNullOrWhiteSpace(request) || ClockTime().IsMatch(request) || Weekday().IsMatch(request) || DateWords().IsMatch(request) || Day().IsMatch(request))
        {
            return null;
        }

        var matches = Duration().Matches(request);
        if (matches.Count != 1 || SimpleDuration().Match(matches[0].Value) is not { Success: true } duration)
        {
            return null;
        }

        var amount = duration.Groups["n"].Value.ToLowerInvariant() switch
        {
            "en" or "et" => 1.0,
            "to" => 2.0,
            "tre" => 3.0,
            "fire" => 4.0,
            "fem" => 5.0,
            "seks" => 6.0,
            "syv" => 7.0,
            "otte" => 8.0,
            "ni" => 9.0,
            "ti" => 10.0,
            "tyve" => 20.0,
            "tredive" => 30.0,
            "halvanden" => 1.5,
            var n when n.StartsWith("en halv", StringComparison.Ordinal) || n.StartsWith("et halvt", StringComparison.Ordinal) => 0.5,
            var n when double.TryParse(n, System.Globalization.CultureInfo.InvariantCulture, out var value) => value,
            _ => 0.0
        };
        var unit = duration.Groups["u"].Value.ToLowerInvariant() switch
        {
            var u when u.StartsWith("minut", StringComparison.Ordinal) => 1,
            var u when u.StartsWith("time", StringComparison.Ordinal) => 60,
            var u when u.StartsWith("kvarter", StringComparison.Ordinal) => 15,
            _ => 0
        };
        var minutes = (int)Math.Round(amount * unit);
        return unit > 0 && minutes is >= 1 and <= 24 * 60 ? minutes : null;
    }

    /// <summary>
    /// Klokkeslættet i dueAt passer med det, brugeren sagde. Siger beskeden præcis ét klokkeslæt (»kl. 19«, »9:30«), og er dueAt et klokkeslæt, en ugedag og
    /// et klokkeslæt eller dansk tid med et andet klokkeslæt, får dueAt brugerens klokkeslæt (»i aften kl. 7« er 19:00). Målingen i step 94: »i aften kl.
    /// 19« blev skrevet som 21:00 i det skjulte kald, og påmindelsen kom to timer for sent. Rører ikke UTC med Z, en forskydning, et Unix-tidsstempel og
    /// beskeder, hvor klokkeslættet kun er et udgangspunkt (»30 minutter før«, »om to timer«).
    /// </summary>
    public static string AgreeWithClock(string? request, string dueAt)
    {
        if (string.IsNullOrWhiteSpace(request) || Duration().IsMatch(request) || Offset().IsMatch(request) || DueClock().Match(dueAt.Trim()) is not { Success: true } due)
        {
            return dueAt;
        }

        if (SingleClock(request) is not var (hour, minute))
        {
            return dueAt;
        }

        var dueHour = int.Parse(due.Groups["h"].Value, System.Globalization.CultureInfo.InvariantCulture);
        var dueMinute = int.Parse(due.Groups["m"].Value, System.Globalization.CultureInfo.InvariantCulture);
        return dueHour == hour && dueMinute == minute ? dueAt : $"{due.Groups["prefix"].Value}{hour:00}:{minute:00}";
    }

    // »husk mig på«, »mind mig om«, »påmind mig«, »remind me« og at oprette, lave eller sætte en påmindelse. Navneordet alene (»Har jeg en påmindelse?«,
    // »Vis mine påmindelser«) er ingen opgave.
    [GeneratedRegex(
        @"\bhusk(?:e)?\s+(?:lige\s+)?mig\s+(?:lige\s+)?(?:på|om|til)\b|\b(?:mind|minde)\s+(?:lige\s+)?mig\b|\bpåmind(?:e)?\s+(?:lige\s+)?mig\b|\bremind\s+me\b" +
        @"|\b(?:opret|oprette|lav|lave|sæt|sætte|tilføj|tilføje|indstil)\s+(?:mig\s+)?(?:lige\s+)?(?:en|et)\s+(?:ny\s+)?(?:påmindelse|reminder|alarm)\b" +
        @"|\bsend\s+mig\s+(?:lige\s+)?(?:en|et)\s+(?:påmindelse|notifikation|push(?:-?besked)?)\b|\b(?:have|få|giv\s+mig)\s+(?:en|et)\s+(?:ny\s+)?(?:påmindelse|reminder)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Asks();

    // »Husk at ringe til mor kl. 15.« Kun først i en sætning og ikke »husk, at …«, som er noget, der skal huskes.
    [GeneratedRegex(@"(?:^|[.!?]\s+)(?:(?:og|så)\s+)?husk\s+(?:lige\s+)?(?:at|på)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex RememberTo();

    [GeneratedRegex(@"\bgiv\s+(?:lige\s+)?mig\s+(?:lige\s+)?besked\b|\bsig\s+til\s+mig\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex GiveNotice();

    // »Lav ikke en påmindelse«, »husk mig ikke på det«, »du skal ikke minde mig om det«.
    [GeneratedRegex(
        @"\b(?:lav|opret|sæt|mind|påmind|husk)\s+(?:mig\s+)?(?:lige\s+)?ikke\b|\bikke\s+(?:lave|oprette|sætte|minde|påminde|huske)\b|\bbehøver\s+ikke\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Refusal();

    // En påmindelse i kalenderen er en aftale (Opret aftale), ikke en påmindelse.
    [GeneratedRegex(@"\bkalender\w*", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Calendar();

    [GeneratedRegex(@"\b(?:slet|slette|fjern|fjerne|aflys|aflyse|annuller|annullér|annullere)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Removal();

    // »kl. 15«, »kl 15.30«, »klokken 9«, »15:30«, »15.30«.
    [GeneratedRegex(@"\bkl(?:\.|okken)?\s*\d|\b(?:[01]?\d|2[0-3])[:.][0-5]\d\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ClockTime();

    // »om 10 minutter«, »om en time«, »om et kvarter«, »om to dage«, »om en halv time«, »om en uge«.
    [GeneratedRegex(
        @"\bom\s+(?:\d+|en|et|to|tre|fire|fem|seks|syv|otte|ni|ti|tyve|tredive|halvanden|en\s+halv|et\s+halvt|et\s+par)\s+(?:minut\w*|time\w*|kvarter\w*|dag\w*|uge\w*|måned\w*|sekund\w*)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Duration();

    [GeneratedRegex(@"\bi\s+(?:dag|morgen|overmorgen|aften|eftermiddag|formiddag|morges|nat)\b|\bom\s+(?:morgenen|aftenen|eftermiddagen|formiddagen)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Day();

    [GeneratedRegex(@"\b(?:mandag|tirsdag|onsdag|torsdag|fredag|lørdag|søndag)\b|\bnæste\s+(?:uge|måned)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Weekday();

    // Datoer: »den 15. december«, »2026-12-24«, »i weekenden«, »til jul«.
    [GeneratedRegex(
        @"\b\d{1,2}\.?\s*(?:januar|februar|marts|april|maj|juni|juli|august|september|oktober|november|december)\b|\b\d{4}-\d{2}-\d{2}\b|\bweekend\w*|\b(?:til|i)\s+(?:jul|påske)\w*",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex DateWords();

    // Et svar, der kun er et klokkeslæt: »17«, »kl. 17«, »17.30«, »9:15«.
    [GeneratedRegex(@"^\s*(?:kl\.?\s*|klokken\s+)?(?:[01]?\d|2[0-3])(?:[:.][0-5]\d)?\s*[.!]?\s*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex BareClock();

    // De klokkeslæt, brugeren sagde: »kl. 19«, »klokken 9.30« og »9:30«. Et tal med punktum alene (»15.12«) kan være en dato og tæller ikke.
    [GeneratedRegex(@"\bkl(?:\.|okken)?\s*(?<h>\d{1,2})(?:[:.](?<m>\d{2}))?\b|\b(?<h>[01]?\d|2[0-3]):(?<m>[0-5]\d)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex StatedClocks();

    // dueAt, der slutter med et klokkeslæt i dansk tid: »19:00«, »mandag 08:00« og »2026-12-09T19:00« (ikke Z, forskydninger og Unix-tidsstempler).
    [GeneratedRegex(
        @"^(?<prefix>(?:\d{4}-\d{2}-\d{2}[T ]|(?:mandag|tirsdag|onsdag|torsdag|fredag|lørdag|søndag|monday|tuesday|wednesday|thursday|friday|saturday|sunday)\s+(?:kl\.?\s*)?)?)(?<h>\d{1,2})[:.](?<m>\d{2})(?::\d{2})?$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex DueClock();

    // Klokkeslættet er kun et udgangspunkt: »30 minutter før«, »en time efter«, »inden kl. 15«.
    [GeneratedRegex(@"\b(?:før|efter|inden|forinden|senest|tidligst)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Offset();

    // Kun en ugedag (ikke »næste uge« og »næste måned«).
    [GeneratedRegex(@"^(?:mandag|tirsdag|onsdag|torsdag|fredag|lørdag|søndag)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex WeekdayName();

    // En dag uden måned: »den 15.«, »d. 5«, »15/12«, »15-12« (klokkeslættene er fjernet først).
    [GeneratedRegex(@"\bden\s+\d{1,2}\b|\bd\.\s*\d{1,2}\b|\b\d{1,2}[./-]\d{1,2}\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ExplicitDay();

    // »i aften«, »om eftermiddagen«: »kl. 7« er så 19:00.
    [GeneratedRegex(@"\b(?:aften|aftenen|eftermiddag\w*|natten|nat)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Afternoon();

    // Det stykke tid, Duration fandt: »om en time«, »om 20 minutter«, »om en halv time« og »om tre kvarter« (ikke dage, uger og måneder).
    [GeneratedRegex(@"^om\s+(?<n>\d+|en\s+halv|et\s+halvt|halvanden|en|et|to|tre|fire|fem|seks|syv|otte|ni|ti|tyve|tredive)\s+(?<u>minut\w*|time\w*|kvarter\w*)$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SimpleDuration();
}
