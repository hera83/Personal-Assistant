using System.Text.Json;
using System.Text.RegularExpressions;
using api.Infrastructure.AiAdapters.Dtos;
using api.Tools.PersonFactAdding;
using api.Tools.TechnicalNotes;

namespace api.Managers.Conversations;

/// <summary>Hvad en besked beder om at gemme på en person (step 79).</summary>
public enum PersonWriteKind
{
    None,

    /// <summary>En oplysning om personen (add_person_fact).</summary>
    Fact,

    /// <summary>En teknisk note: et id, et API, en MCP-server eller hvordan en funktion bruges (save_technical_note).</summary>
    Technical
}

/// <summary>
/// Beder beskeden om at gemme noget på en person (step 79)? Loggen 2026-12-08 viste, at »Find hende i Dexcom og gem hendes id« blev en dokumentopgave
/// (step 64), fordi ordet »gem« sendte modellen til create_file, og at »du skal gemme id'et på hendes personregistrering« gik samme vej, fordi beskeden
/// også nævnte et dokument. En sådan besked er derfor en skriveopgave (WriteTask.PersonFact eller WriteTask.TechnicalNote) og aldrig en dokumentopgave.
/// <list type="bullet">
/// <item>Beskeden beder om at gemme, huske, notere eller registrere noget (»gem«, »husk«, »notér«, »registrér«), eller om at skrive eller tilføje
/// noget på en person eller i personregistret. Et spørgsmål (»Hvad har du gemt om Sofie?«, »Kan du huske, hvad Oliver går til?«) og en oplæsning
/// er ikke en opgave.</item>
/// <item>Nævner den personregistret eller en personregistrering, er det altid en opgave, også når den nævner et dokument.</item>
/// <item>Ellers skal den handle om en person (mentionsPerson: navn, relationsord eller »hun« og »han« efter en besked om personen, eller »på mig«),
/// og den må ikke nævne dokumenter, filer, mapper, kalenderen, påmindelser, hukommelsen, arbejdsmappen eller vedhæftninger. Den skal sige, hvad der
/// gemmes (»gem, at …«), hvem det gemmes på (»på Sofie«, »på hende«) eller være teknisk.</item>
/// <item>Teknisk er den, når den nævner et id, et API, en MCP-server, en funktion, et værktøj, et endpoint, »teknisk« eller navnet på en af de
/// eksterne servere (sources).</item>
/// <item>Step 81: »Sofie går til håndbold om mandagen. Gem det.« siger, hvad der gemmes, i sætningen før »gem det« (StatementThenSave). Målingen viste,
/// at den blev en dokumentopgave (create_file) i 2 af 2 forsøg. Sætningen før skal være et udsagn, ikke en ordre som »Lav en huskeliste …«.</item>
/// </list>
/// Ren hjælper uden afhængigheder.
/// </summary>
public static partial class PersonWriteTask
{
    /// <summary>Hvor meget modellen må skrive i det skjulte kald. Én kort sætning.</summary>
    public const int MaxTokens = 256;

    /// <summary>Den skjulte instruktion, når modellen ikke har gemt oplysningen efter skubbene. Gemmes og vises aldrig.</summary>
    public const string FactInstruction =
        "Skriv nu den oplysning, brugeren bad dig gemme på en person: personen (navnet, et relationsord som »min datter«, eller »mig« for brugeren " +
        "selv, aldrig »hun« eller »han«) og oplysningen som én kort sætning på dansk ud fra brugerens besked. Svar kun med JSON med felterne person og text.";

    /// <summary>Den skjulte instruktion, når modellen ikke har gemt den tekniske note efter skubbene. Gemmes og vises aldrig.</summary>
    public const string TechnicalInstruction =
        "Skriv nu den tekniske note, brugeren bad dig gemme på en person: personen (navnet, et relationsord som »min datter«, eller »mig« for brugeren " +
        "selv, aldrig »hun« eller »han«) og noten som én kort, konkret sætning på dansk med id'er og funktionsnavne præcis, som de står i samtalen. " +
        "Svar kun med JSON med felterne person og text.";

    public static readonly JsonElement Schema = JsonDocument.Parse("""
        {
          "type": "object",
          "properties": {
            "person": { "type": "string" },
            "text": { "type": "string" }
          },
          "required": ["person", "text"]
        }
        """).RootElement.Clone();

    /// <summary>
    /// Hvad beskeden beder om at gemme på en person. mentionsPerson: beskeden nævner en person i registret eller brugeren selv (PersonMentions.Named).
    /// sources: navnene på de eksterne servere, hvis funktioner modellen har (null for de indbyggede).
    /// </summary>
    public static PersonWriteKind Detect(string? text, bool mentionsPerson, IEnumerable<string?> sources)
    {
        if (string.IsNullOrWhiteSpace(text) || ProjectBriefTask.IsQuestionOrReadAloud(text) || RememberQuestion().IsMatch(text) ||
            !AsksToSave(text))
        {
            return PersonWriteKind.None;
        }

        if (!NamesRegister().IsMatch(text))
        {
            if (OtherPlace().IsMatch(text) || DocumentReference.Refers(text) || !(mentionsPerson || SelfTarget().IsMatch(text)))
            {
                return PersonWriteKind.None;
            }

            // »Gem en indkøbsliste« handler ikke om personen, selv om personen er nævnt før. Beskeden skal sige, hvad der gemmes, på hvem, eller være teknisk.
            if (!That().IsMatch(text) && !Target().IsMatch(text) && !IsTechnical(text, sources) && !StatementThenSave(text))
            {
                return PersonWriteKind.None;
            }
        }

        return IsTechnical(text, sources) ? PersonWriteKind.Technical : PersonWriteKind.Fact;
    }

    /// <summary>
    /// Opgaven til beskeden, eller null. Uden Tekniske noter bliver en teknisk opgave en oplysning (den skal så godkendes). En oplysning bliver aldrig en
    /// teknisk note, fordi tekniske noter gemmes uden at spørge, og brugeren kan have slået Tilføj oplysning om person fra.
    /// </summary>
    public static WriteTask? For(string? text, bool mentionsPerson, IReadOnlyCollection<string> available, IEnumerable<string?> sources) =>
        Detect(text, mentionsPerson, sources) switch
        {
            PersonWriteKind.Technical when available.Contains(TechnicalNotesTool.SaveFunction) => WriteTask.TechnicalNote,
            PersonWriteKind.Technical or PersonWriteKind.Fact when available.Contains(PersonFactAddingTool.FunctionName) => WriteTask.PersonFact,
            _ => null
        };

    /// <summary>Kaldet af function (add_person_fact eller save_technical_note) med personen og teksten fra svaret (også i en kodeblok), ellers null.</summary>
    public static AiToolCallDto? TryParse(string text, string function)
    {
        if (DocumentDraft.ParseObject(text) is not { } root ||
            !root.TryGetProperty("person", out var personElement) || personElement.ValueKind != JsonValueKind.String ||
            !root.TryGetProperty("text", out var textElement) || textElement.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        var person = personElement.GetString()?.Trim();
        var content = textElement.GetString()?.Trim();
        return string.IsNullOrWhiteSpace(person) || string.IsNullOrWhiteSpace(content)
            ? null
            : DocumentDraft.Call(function, new { person, text = content });
    }

    /// <summary>Om beskeden beder om at gemme noget: gem, husk, notér, registrér, eller skriv og tilføj på en person eller i personregistret.</summary>
    private static bool AsksToSave(string text) =>
        SaveVerb().IsMatch(text) || WeakVerb().IsMatch(text) && (Target().IsMatch(text) || NamesRegister().IsMatch(text));

    /// <summary>
    /// Et udsagn og så »gem det«, »husk det« eller »notér det« (også efter et komma og med »lige«): det, der skal gemmes, er udsagnet. Udsagnet har
    /// mindst tre ord og starter ikke med en ordre (»Lav«, »Skriv«, »Find« …), så »Lav en huskeliste til Sofie. Gem det.« ikke er en oplysning.
    /// </summary>
    private static bool StatementThenSave(string text)
    {
        var match = PronounSave().Match(text);
        if (!match.Success)
        {
            return false;
        }

        var statement = text[..match.Index].Trim().TrimEnd('.', '!', ',', ';').Trim();
        return statement.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length >= 3 && !Imperative().IsMatch(statement);
    }

    private static bool IsTechnical(string text, IEnumerable<string?> sources) =>
        Technical().IsMatch(text) || sources
            .Where(x => !string.IsNullOrWhiteSpace(x) && x.Trim().Length >= 2)
            .Distinct()
            .Any(x => Regex.IsMatch(text, @"(?<![\p{L}\p{N}])" + Regex.Escape(x!.Trim()) + @"(?![\p{L}\p{N}])",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant));

    // »gem«, »gemme«, »gemmer«, »gemmes« (ikke »gemt«), »husk«, »huske at«, »notér«, »notere«, »noter« først i en sætning eller efter du, og eller så
    // (ellers er »noter« navneordet), og »registrér«.
    [GeneratedRegex(
        @"\bgem(?:me|mer|mes)?\b|\bhusk\b|\bhuske\s*,?\s+at\b|\bnotér\b|\bnotere\b|(?:^|[.!?]\s*|\b(?:du|og|så)\s+)noter\b|\bregistr(?:ér|er|ere)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SaveVerb();

    [GeneratedRegex(@"\b(?:skriv|skrive|tilføj|tilføje)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex WeakVerb();

    // Hvem det gemmes på: »på Sofie«, »under min søn«, »hos hende«, »på mig«. Et navn skal stå med stort.
    [GeneratedRegex(@"(?i:\b(?:på|under|hos))\s+(?:\p{Lu}|(?i:mig|hende|ham|min|mit|mine|vores|personen|personens)\b)", RegexOptions.CultureInvariant)]
    private static partial Regex Target();

    [GeneratedRegex(@"\b(?:på|om|under|hos)\s+mig\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SelfTarget();

    [GeneratedRegex(@"\bat\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex That();

    // »Gem det.«, », gem det«, »Husk lige det.«, »Notér det.« efter et udsagn (også uden tegn, som talegenkendelsen skriver det), ikke først i
    // beskeden og ikke »gem det som et dokument«.
    [GeneratedRegex(
        @"(?<!^\s*)\b(?:og\s+)?(?:gem|husk|notér|noter|registrér)\s+(?:lige\s+)?(?:det|dét)\b(?!\s+(?:som|i|under)\s+(?:et|en|min|mine|\w*dokument|\w*fil))",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex PronounSave();

    // En ordre først i udsagnet: så er det noget, assistenten skal lave, og ikke en oplysning.
    [GeneratedRegex(
        @"^(?:lav|lave|skriv|skrive|opret|find|giv|send|læs|søg|hent|beregn|regn|lad|tag|sæt|kan\s+du|vil\s+du|må\s+jeg)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Imperative();

    [GeneratedRegex(@"\bperson\s*-?\s*regist\w*|\bpersonkort\w*", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex NamesRegister();

    [GeneratedRegex(
        @"\b(?:kalender\w*|påmind\w*|hukommelse\w*|arbejdsmappe\w*|kladde\w*|vedhæft\w*)\b|\bhusk\s+mig\s+på\b|\bmind\s+mig\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex OtherPlace();

    [GeneratedRegex(@"\b(?:kan|kunne)\s+du\s+huske\b|\bhusker\s+du\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex RememberQuestion();

    [GeneratedRegex(
        @"\bid\b|\bapi(?:et|er|erne)?\b|\bmcp\b|\bfunktion(?:en|er|erne)?\b|\bværktøj(?:et|er|erne)?\b|\bendpoint\w*|\btekniske?\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Technical();
}
