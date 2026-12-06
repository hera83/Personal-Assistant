using System.Text.Json;
using api.Infrastructure.AiAdapters.Dtos;

namespace api.Managers.Conversations;

/// <summary>
/// Den sidste udvej i en oplæsningsopgave (step 65), som DocumentDraft er det i en opgave om at gemme: har modellen brugt skubbene uden at kalde
/// read_document_aloud, skriver den stien i et skjult kald med et JSON-skema, og samtalen kalder funktionen med den. Svarer brugeren på spørgsmålet om,
/// hvad der skal springes over, kendes stien, og modellen skriver kun det, der skal springes over. Målingen med tale (gemma4:e4b-it-qat) viste, at
/// modellen svarede »Jeg starter oplæsningen af opskriften …« og »… er startet.« uden at kalde funktionen, også efter to skub.
/// </summary>
public static class ReadAloudDraft
{
    /// <summary>Hvor meget modellen må skrive. En sti eller en kort liste.</summary>
    public const int MaxTokens = 256;

    /// <summary>Navnene, modellen kan svare med i skip (de samme, funktionen forstår, ReadAloudSkipping).</summary>
    public static readonly string[] SkipNames = ["indholdsfortegnelse", "tabeller", "kildeliste", "bilag"];

    /// <summary>Den skjulte instruktion (rolle bruger), når brugeren har bedt om at få et dokument læst op. Gemmes og vises aldrig.</summary>
    public const string Instruction =
        "Skriv nu stien til det dokument, brugeren bad dig læse op: stien fra titeltræet, eller navnet, som brugeren sagde det, så finder funktionen " +
        "det dokument, der ligner. Svar kun med JSON med feltet path.";

    /// <summary>
    /// Den skjulte instruktion i en samtale i et projekt (step 69): projektbeskrivelsen hedder Projektbeskrivelse i alle projekter, og navnet findes
    /// først blandt projektets filer.
    /// </summary>
    public const string ProjectInstruction =
        "Skriv nu stien til det dokument, brugeren bad dig læse op: stien fra titeltræet, eller navnet, som brugeren sagde det, så finder funktionen " +
        "det dokument, der ligner, først blandt projektets filer. Er det projektbeskrivelsen, så skriv Projektbeskrivelse. Svar kun med JSON med feltet path.";

    /// <summary>Den skjulte instruktion, når brugeren har svaret på spørgsmålet om, hvad der skal springes over i oplæsningen af path.</summary>
    public static string AnswerInstruction(string path) =>
        $"Brugeren har svaret på spørgsmålet om, hvad der skal springes over i oplæsningen af \"{path}\". Skriv det, brugeren vil have sprunget over " +
        $"({string.Join(", ", SkipNames)}), eller en tom liste, hvis det hele skal læses op. Svar kun med JSON med feltet skip.";

    public static readonly JsonElement Schema = DocumentDraft.PathSchema;

    public static readonly JsonElement AnswerSchema = JsonDocument.Parse($$"""
        {
          "type": "object",
          "properties": {
            "skip": { "type": "array", "items": { "type": "string", "enum": [{{string.Join(", ", SkipNames.Select(x => $"\"{x}\""))}}] } }
          },
          "required": ["skip"]
        }
        """).RootElement.Clone();

    /// <summary>Kaldet af function (read_document_aloud) med path fra svaret, også i en kodeblok, ellers null. Uden skip, så funktionen selv spørger.</summary>
    public static AiToolCallDto? TryParse(string text, string function) => DocumentDraft.TryParsePath(text, function);

    /// <summary>
    /// Kaldet af function med path og skip fra svaret på spørgsmålet, ellers null. Navnene i skip er tekst, og funktionen afviser dem, den ikke kender.
    /// </summary>
    public static AiToolCallDto? TryParseAnswer(string text, string function, string path)
    {
        if (DocumentDraft.ParseObject(text) is not { } root ||
            !root.TryGetProperty("skip", out var skipElement) || skipElement.ValueKind != JsonValueKind.Array ||
            skipElement.EnumerateArray().Any(x => x.ValueKind != JsonValueKind.String))
        {
            return null;
        }

        var skip = skipElement.EnumerateArray().Select(x => x.GetString()!.Trim()).Where(x => x.Length > 0).Distinct().ToArray();
        return DocumentDraft.Call(function, new { path, skip });
    }
}
