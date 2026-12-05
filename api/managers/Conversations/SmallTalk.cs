using System.Text.RegularExpressions;

namespace api.Managers.Conversations;

/// <summary>
/// Afslutninger (step 40): en besked, der kun er "tak", "ok", "det var det" eller "farvel", er en afslutning og ikke en opgave. Grundlinjen i step 38
/// viste, at ingen af modellerne svarede kort: de spurgte om mere ("Er der andet, jeg kan hjælpe dig med?"), og gemma4:e4b-it-qat svarede på datolinjen
/// foran beskeden i stedet for på det korte ord ("Jeg har noteret mig, at det er onsdag den 2. december …" som svar på "ok"). Afslutninger afgøres
/// derfor med en regel og ikke med en model, og de sendes uden konteksten foran. Ren hjælper uden afhængigheder.
/// </summary>
public static class SmallTalk
{
    // Svaret på en afslutning er en fast, kort sætning på rigtigt dansk. Målingen i step 40 viste, at begge modeller skrev dårligt dansk ("Selv tiger",
    // "De velkomne!", "Selvfølgelig, rør ikke ved noget!") og ofte et spørgsmål, selv med en instruktion om det modsatte. Et svar uden modelkald er også
    // øjeblikkeligt, og ingen prompt, der skal evalueres, kan få modellen til at svare på noget andet.
    private static readonly string[] ThanksReplies = ["Selv tak!", "Det var så lidt.", "Det var så lidt!", "Det var så lidt, selv tak."];
    private static readonly string[] AcknowledgementReplies = ["Fint.", "Godt.", "Super.", "Fint, sig til, hvis der er mere."];
    private static readonly string[] GoodbyeReplies = ["Vi ses!", "Hav en god dag!", "Farvel!"];

    /// <summary>Alle faste svar (til test).</summary>
    public static IReadOnlyCollection<string> Replies { get; } = [.. ThanksReplies, .. AcknowledgementReplies, .. GoodbyeReplies];

    /// <summary>
    /// Det faste svar på en afslutning (se IsClosing). pick vælger blandt svarene, så det ikke er det samme hver gang: giv et tilfældigt tal.
    /// </summary>
    public static string Reply(string text, int pick)
    {
        var normalized = Normalize(text);
        var replies = Goodbye.IsMatch(normalized) ? GoodbyeReplies : Thanks.IsMatch(normalized) ? ThanksReplies : AcknowledgementReplies;
        return replies[(pick & int.MaxValue) % replies.Length];
    }

    private const string ThanksWords = "tusind|mange|en stor|så mange|mange tusind|stor";
    private const string Praise = "ok|okay|okey|fint|super|perfekt|godt|fedt|nice|dejligt|aha";

    private static readonly Regex Thanks = new(
        $@"^(?:(?:{Praise})\s+)?(?:(?:{ThanksWords})\s+)?tak(?:\s+tak)?(?:\s+(?:skal du have|for hjælpen|for det|for i dag|for nu|for svaret|for hjælp|for info|for informationen|for din hjælp|for at hjælpe|for alt|for det hele|for i aften|igen))*$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    // Et ok er en afslutning, medmindre assistenten lige har spurgt om noget: så er det svaret på spørgsmålet.
    private static readonly Regex Acknowledgement = new(
        @"^(?:(?:nå|aha)\s+)?(?:ok|okay|okey|fint|super|perfekt|godt|fedt|nice|dejligt|forstået|det er fint|det er godt|det var det|det var alt|det var det hele|det er alt|det er det hele|det lyder godt|det lyder fint|det er helt fint)(?:\s+(?:tak|så|nu))?$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly Regex Goodbye = new(
        @"^(?:farvel|hej hej|vi ses|vi snakkes|vi snakkes ved|på gensyn|godnat|ha en god (?:dag|aften|weekend|nat)|hav en god (?:dag|aften|weekend|nat)|god weekend)$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    // "Er der andet, jeg kan hjælpe dig med?" er et tilbud og ikke et spørgsmål, brugeren skal svare på.
    private static readonly Regex GenericOffer = new(
        @"(?:\b(?:andet|noget andet|mere|noget mere|yderligere)\b.{0,60}\b(?:hjælpe|gøre|brug for)\b|\bhjælpe\b.{0,40}\b(?:andet|mere|videre)\b)",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    /// <summary>
    /// Er hele beskeden en afslutning? previousAssistantText er assistentens forrige svar (eller null). Har den lige stillet et spørgsmål, er "ok",
    /// "fint" og "tak" et svar på det og ikke en afslutning, medmindre det var et almindeligt tilbud om mere hjælp.
    /// </summary>
    public static bool IsClosing(string text, string? previousAssistantText)
    {
        var normalized = Normalize(text);
        if (normalized.Length == 0 || normalized.Split(' ').Length > 8)
        {
            return false;
        }

        if (AskedSomething(previousAssistantText))
        {
            return false;
        }

        return Thanks.IsMatch(normalized) || Acknowledgement.IsMatch(normalized) || Goodbye.IsMatch(normalized);
    }

    /// <summary>Slutter assistentens svar med et spørgsmål, som brugeren skal svare på? Emojis og mellemrum til sidst tæller ikke.</summary>
    public static bool AskedSomething(string? previousAssistantText)
    {
        if (string.IsNullOrWhiteSpace(previousAssistantText))
        {
            return false;
        }

        var tail = Regex.Replace(previousAssistantText, @"[\s\p{So}\p{Cs}\p{Sk}\p{Sm}]+$", string.Empty);
        return tail.EndsWith('?') && !GenericOffer.IsMatch(tail.Length > 160 ? tail[^160..] : tail);
    }

    /// <summary>Så mange ord har et kort svar højst (IsShortReply).</summary>
    public const int MaxShortReplyWords = 3;

    /// <summary>
    /// Er beskeden et kort svar i en samtale, der er i gang (step 65): højst 3 ord efter et svar fra assistenten, fx "Ja.", "Nej tak" eller
    /// "Ja, gem den". Så søges der ikke i tidligere samtaler: et kort ord som "ja" passer til mange samtaler, og målingen 2026-12-05 viste, at
    /// "Ja." hentede en tidligere samtale om en oplæsning ind, så modellen svarede på den i stedet for på sit eget spørgsmål.
    /// </summary>
    public static bool IsShortReply(string text, string? previousAssistantText) =>
        !string.IsNullOrWhiteSpace(previousAssistantText) && Normalize(text) is { Length: > 0 } normalized &&
        normalized.Split(' ').Length <= MaxShortReplyWords;

    /// <summary>Små bogstaver, uden tegnsætning og emojis og med ét mellemrum mellem ordene.</summary>
    private static string Normalize(string text) =>
        Regex.Replace(Regex.Replace(text.ToLowerInvariant(), @"[^\p{L}\p{N}\s]", " "), @"\s+", " ").Trim();
}
