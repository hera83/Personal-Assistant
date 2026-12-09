using System.Text.Json;
using System.Text.RegularExpressions;
using api.Infrastructure.AiAdapters.Dtos;
using api.Tools.Diagram;

namespace api.Managers.Conversations;

/// <summary>
/// Hjælperne til en opgave om et procesdiagram (step 98), som <see cref="ChartDraft"/> er det til tal. Skriver modellen Mermaid-koden som tekst i svaret
/// (en kodeblok), i stedet for at kalde show_diagram, laves koden til et kald (<see cref="FromText"/>). Har modellen stadig ikke kaldt funktionen efter et
/// skub, skriver den titlen og koden i et skjult kald med et JSON-skema (<see cref="TryParse"/>), og samtalen kalder funktionen med dem. Ren hjælper.
/// </summary>
public static class DiagramDraft
{
    /// <summary>Hvor meget modellen må skrive i det skjulte kald. Koden er højst <see cref="DiagramBuilder.MaxChars"/> tegn.</summary>
    public const int MaxTokens = 2048;

    /// <summary>Så mange kodeblokke i en tekst bliver til hvert sit diagram.</summary>
    public const int MaxFromText = 5;

    /// <summary>Den skjulte instruktion (rolle bruger). Gemmes og vises aldrig.</summary>
    public const string Instruction =
        "Skriv nu procesdiagrammet, så det bliver vist: title (en kort titel, fx »Sådan oprettes en påmindelse«) og code (Mermaid-koden). Første linje i code er " +
        "slagsen, fx flowchart TD, og så kommer én node eller pil på hver linje. Skriv alle tekster i noderne i dobbelte anførselstegn, fx " +
        "A[\"Start\"] --> B{\"Færdig?\"}, og node-id'er som korte ord uden mellemrum. Skriv kun koden i code, uden kodeblok og uden forklaring. Svar kun med JSON.";

    public static readonly JsonElement Schema = JsonDocument.Parse($$"""
        {
          "type": "object",
          "properties": {
            "title": { "type": "string", "maxLength": 100 },
            "code": { "type": "string", "maxLength": {{DiagramBuilder.MaxChars}} }
          },
          "required": ["title", "code"]
        }
        """).RootElement.Clone();

    private static readonly Regex Fence = new(@"```[ \t]*(?<lang>[\w-]*)[ \t]*\n(?<body>.*?)(?:\n[ \t]*```|\z)", RegexOptions.Singleline | RegexOptions.Compiled);

    /// <summary>Kaldet af function med titlen og koden fra svaret, også i en kodeblok, ellers null (mangler koden, eller kan svaret ikke læses).</summary>
    public static AiToolCallDto? TryParse(string text, string function)
    {
        if (DocumentDraft.ParseObject(text) is not { } root ||
            !root.TryGetProperty("code", out var code) || code.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(code.GetString()))
        {
            return null;
        }

        var arguments = new Dictionary<string, object> { ["code"] = code.GetString()! };
        if (root.TryGetProperty("title", out var title) && title.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(title.GetString()))
        {
            arguments["title"] = title.GetString()!.Trim();
        }

        return DocumentDraft.Call(function, arguments);
    }

    /// <summary>
    /// Kald af function med Mermaid-koden, når modellen skrev den som tekst i stedet for at kalde funktionen: hver kodeblok med sproget mermaid eller en
    /// første linje, der er en slags diagram (højst <see cref="MaxFromText"/>), og ellers hele teksten, når den er kode og ikke andet. Tom liste, når der
    /// ikke er kode i teksten. Selve koden tjekkes af værktøjet, så en ugyldig kode giver modellen en fejl, den kan rette.
    /// </summary>
    public static List<AiToolCallDto> FromText(string text, string function)
    {
        List<AiToolCallDto> calls = [];
        if (string.IsNullOrWhiteSpace(text))
        {
            return calls;
        }

        foreach (Match fence in Fence.Matches(text))
        {
            var body = fence.Groups["body"].Value.Trim();
            var language = fence.Groups["lang"].Value;
            if (body.Length == 0 || !(string.Equals(language, "mermaid", StringComparison.OrdinalIgnoreCase) || (language.Length == 0 && StartsDiagram(body))))
            {
                continue;
            }

            calls.Add(DocumentDraft.Call(function, new { code = body }));
            if (calls.Count == MaxFromText)
            {
                break;
            }
        }

        if (calls.Count == 0)
        {
            var whole = text.Trim();
            if (whole.Contains('\n') && StartsDiagram(whole) && whole.Length <= DiagramBuilder.MaxChars)
            {
                calls.Add(DocumentDraft.Call(function, new { code = whole }));
            }
        }

        return calls;
    }

    private static bool StartsDiagram(string code) =>
        DiagramBuilder.IsKnownStart(code.Split('\n').FirstOrDefault(x => x.Trim().Length > 0 && !x.TrimStart().StartsWith("%%", StringComparison.Ordinal)) ?? string.Empty);
}
