using System.Text.Json;
using System.Text.RegularExpressions;
using api.Infrastructure.AiAdapters.Dtos;

namespace api.Managers.Conversations;

/// <summary>
/// Den sidste udvej i en opgave om at gemme (step 65): har modellen brugt skubbene uden at gemme noget, skriver den dokumentet i et skjult kald med
/// et JSON-skema (stien og indholdet), og samtalen gemmer det med create_file efter den samme bekræftelse som et rigtigt kald. Målingen med
/// gemma4:e4b-it-qat (3 kørsler) gemte kun 2 af 9 gange: modellen skrev et udkast, spurgte om indhold eller mappe eller sagde »… er gemt« uden at
/// kalde funktionen, også efter to skub. Et skema tvinger svaret i form på servere, der kan det (Ollamas format), ligesom vurderingen (step 40).
/// </summary>
public static partial class DocumentDraft
{
    /// <summary>Hvor meget modellen må skrive. Et dokument er længere end et svar.</summary>
    public const int MaxTokens = 4096;

    /// <summary>Den skjulte instruktion (rolle bruger), der aldrig gemmes og aldrig vises.</summary>
    public const string Instruction =
        "Skriv nu dokumentet, brugeren bad dig gemme, helt færdigt ud fra samtalen, dokumenterne og din egen viden, og den sti, det skal gemmes som. " +
        "Stien starter med Dokumenthotel, hvis brugeren ikke har sagt andet, og filen hedder .md. Har du allerede skrevet et udkast, så brug det. " +
        "Skriv aldrig pladsholdere. Svar kun med JSON med felterne path og content.";

    public static readonly JsonElement Schema = JsonDocument.Parse("""
        {
          "type": "object",
          "properties": {
            "path": { "type": "string", "maxLength": 500 },
            "content": { "type": "string" }
          },
          "required": ["path", "content"]
        }
        """).RootElement.Clone();

    /// <summary>
    /// Den skjulte instruktion i en opgave om at finde og læse et dokument (step 65): modellen svarede »Jeg henter lige dine mødenoter …« uden at kalde
    /// en funktion, også efter skubbene. Stien bliver et kald af read_file, og modellen svarer ud fra resultatet.
    /// </summary>
    public const string ReadInstruction =
        "Skriv nu stien til det dokument, der kan svare på brugerens besked: stien fra titeltræet, eller navnet, som brugeren sagde det, så finder " +
        "funktionen det dokument, der ligner. Svar kun med JSON med feltet path.";

    /// <summary>Skemaet, når modellen kun skal skrive en sti (læs og læs op).</summary>
    public static readonly JsonElement PathSchema = JsonDocument.Parse("""
        {
          "type": "object",
          "properties": {
            "path": { "type": "string", "maxLength": 500 }
          },
          "required": ["path"]
        }
        """).RootElement.Clone();

    /// <summary>Kaldet af function med path fra svaret, også i en kodeblok, ellers null.</summary>
    public static AiToolCallDto? TryParsePath(string text, string function)
    {
        if (ParseObject(text) is not { } root || !root.TryGetProperty("path", out var pathElement) || pathElement.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        var path = pathElement.GetString()?.Trim();
        return string.IsNullOrWhiteSpace(path) || path.Contains('\n') ? null : Call(function, new { path });
    }

    /// <summary>
    /// Kaldet af function (create_file) med path og content fra svaret, også når serveren ikke kan tvinge JSON og svaret står i en kodeblok, ellers null.
    /// Stien og indholdet skal begge have tekst. Stien rettes af create_file som andre stier (DocumentPathFixer).
    /// </summary>
    public static AiToolCallDto? TryParse(string text, string function)
    {
        if (ParseObject(text) is not { } root ||
            !root.TryGetProperty("path", out var pathElement) || pathElement.ValueKind != JsonValueKind.String ||
            !root.TryGetProperty("content", out var contentElement) || contentElement.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        var path = pathElement.GetString()?.Trim();
        var content = contentElement.GetString();
        if (string.IsNullOrWhiteSpace(path) || string.IsNullOrWhiteSpace(content) || path.Contains('\n'))
        {
            return null;
        }

        return Call(function, new { path, content = content.Trim() });
    }

    /// <summary>Objektet i et svar efter et skema, også i en kodeblok, når serveren ikke kan tvinge JSON, ellers null.</summary>
    internal static JsonElement? ParseObject(string text)
    {
        if (string.IsNullOrWhiteSpace(text) || text.Length > TextToolCall.MaxChars)
        {
            return null;
        }

        var body = text.Trim();
        if (CodeFence().Match(body) is { Success: true } fence)
        {
            body = fence.Groups["body"].Value.Trim();
        }

        try
        {
            using var document = JsonDocument.Parse(body);
            return document.RootElement.ValueKind == JsonValueKind.Object ? document.RootElement.Clone() : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>Et kald af function med argumenterne, som samtalen kører som et rigtigt kald.</summary>
    internal static AiToolCallDto Call(string function, object arguments)
    {
        using var document = JsonDocument.Parse(JsonSerializer.Serialize(arguments));
        return new AiToolCallDto
        {
            Id = $"draft_call_{Guid.NewGuid():N}",
            Name = function,
            Arguments = document.RootElement.Clone()
        };
    }

    [GeneratedRegex(@"^```[A-Za-z_]*[ \t]*\r?\n(?<body>[\s\S]*?)\r?\n?```$")]
    private static partial Regex CodeFence();
}
