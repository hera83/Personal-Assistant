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
/// påmindelse« og »have en påmindelse«. Modellen spørger selv om tidspunktet, hvis beskeden ikke har et.</item>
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
        "brugeren siger et klokkeslæt i dag eller i morgen og det næste gang uret viser det er meningen, ellers dansk tid som YYYY-MM-DDTHH:mm ud fra " +
        "dato og klokkeslæt i beskeden før brugerens besked). Er påmindelsen gentaget, så skriv recurrence: daily, weekly eller monthly. Svar kun med JSON.";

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
        Detect(text) && available.Contains(ReminderCreatingTool.FunctionName) ? WriteTask.Reminder : null;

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
    public static bool HasTime(string text) => HasConcreteTime(text) || Weekday().IsMatch(text);

    /// <summary>Om beskeden siger et klokkeslæt, et stykke tid eller i dag, i morgen eller i aften.</summary>
    public static bool HasConcreteTime(string text) => ClockTime().IsMatch(text) || Duration().IsMatch(text) || Day().IsMatch(text);

    /// <summary>
    /// Kaldet af function (create_reminder) med teksten og tidspunktet fra svaret (også i en kodeblok), ellers null. Tidspunktet er inMinutes (mindst 1)
    /// eller dueAt (ikke tomt). Står begge der, bruges inMinutes, fordi en lille model kan skrive 0 eller en tom tekst i det andet felt, og værktøjet
    /// afviser begge dele.
    /// </summary>
    public static AiToolCallDto? TryParse(string text, string function)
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
        return string.IsNullOrEmpty(dueAt) ? null : DocumentDraft.Call(function, new { text = reminderText, dueAt, recurrence });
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
}
