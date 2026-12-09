using System.Text.Json;
using api.Infrastructure.AiAdapters.Dtos;

namespace api.Managers.Conversations;

/// <summary>
/// Den sidste udvej i en opgave om et diagram (step 97), som DocumentDraft er det i en opgave om at gemme: har modellen brugt et skub uden at kalde
/// show_chart, skriver den titlen (og tallene, når de ikke ligger i et kald af en funktion) i et skjult kald med et JSON-skema, og samtalen kalder
/// funktionen med dem. Målingen med tale (gemma4:e4b-it-qat) viste, at modellen hentede tallene og svarede »Der er et diagram …« uden at kalde
/// funktionen, også efter skub: kun 2 af 15 forløb viste et diagram. Tallene tages fra funktionens resultat (from), så modellen ikke skriver dem af,
/// og feltet med tiden og feltet med værdien findes af funktionen selv.
/// </summary>
public static class ChartDraft
{
    /// <summary>Hvor meget modellen må skrive. Med tallene selv er det op til MaxPoints punkter.</summary>
    public const int MaxTokens = 1024;

    /// <summary>Så mange punkter modellen højst skriver selv (en statistik, ikke en måleserie).</summary>
    public const int MaxPoints = 60;

    /// <summary>Så mange rækker resultatet mindst har, før det er en måleserie, diagrammet kan tages fra.</summary>
    public const int MinRows = 2;

    /// <summary>
    /// Den skjulte instruktion (rolle bruger), når tallene ligger i resultatet af en funktion. Gemmes og vises aldrig. Modellen skriver kun titlen og
    /// akserne, for tallene tages fra funktionen.
    /// </summary>
    public static string FromInstruction(string function) =>
        $"Du har tallene til diagrammet i svaret fra {function}. Skriv nu titlen og akserne, så diagrammet bliver vist: title (en kort titel, fx " +
        "»Sofies blodsukker de sidste 24 timer«), unit (enheden på tallene, fx mmol/L, eller en tom tekst) og yLabel (hvad tallene er, fx Blodsukker). " +
        "Tallene skal ikke skrives. Svar kun med JSON.";

    /// <summary>Den skjulte instruktion, når tallene er få og står i svarene eller i beskeden, så modellen skriver dem selv.</summary>
    public const string PointsInstruction =
        "Skriv nu tallene, som diagrammet skal vise, ud fra svarene og beskeden: title (en kort titel), unit (enheden på tallene, eller en tom tekst), " +
        "yLabel (hvad tallene er) og points (en liste med x, som er navnet eller tidspunktet, og y, som er tallet). Svar kun med JSON.";

    public static readonly JsonElement FromSchema = JsonDocument.Parse("""
        {
          "type": "object",
          "properties": {
            "title": { "type": "string", "maxLength": 100 },
            "unit": { "type": "string", "maxLength": 20 },
            "yLabel": { "type": "string", "maxLength": 60 }
          },
          "required": ["title", "unit", "yLabel"]
        }
        """).RootElement.Clone();

    public static readonly JsonElement PointsSchema = JsonDocument.Parse($$"""
        {
          "type": "object",
          "properties": {
            "title": { "type": "string", "maxLength": 100 },
            "unit": { "type": "string", "maxLength": 20 },
            "yLabel": { "type": "string", "maxLength": 60 },
            "points": {
              "type": "array",
              "minItems": 1,
              "maxItems": {{MaxPoints}},
              "items": {
                "type": "object",
                "properties": {
                  "x": { "type": "string", "maxLength": 60 },
                  "y": { "type": "number" }
                },
                "required": ["x", "y"]
              }
            }
          },
          "required": ["title", "unit", "yLabel", "points"]
        }
        """).RootElement.Clone();

    /// <summary>
    /// Den seneste af funktionerne, der lykkedes, hvis hele resultat har en liste med mindst <see cref="MinRows"/> rækker, ellers null. Den er
    /// tallene til diagrammet (en måleserie), og modellen skal ikke skrive dem af. Vil brugeren have søjler (<paramref name="kind"/> er bar), tæller en liste
    /// med flere rækker end et søjlediagram kan have ikke med (en dag med målinger hvert femte minut er ikke 288 søjler, men et par tal om fordelingen), og så
    /// skriver modellen selv de få søjler.
    /// </summary>
    public static string? DataFunction(IEnumerable<string> succeeded, Func<string, string?> lastResult, string chartFunction, string? kind = null) =>
        succeeded.Reverse().Distinct(StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault(name =>
            {
                if (string.Equals(name, chartFunction, StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }

                var rows = api.Tools.Chart.ChartRows.Find(lastResult(name)).Count;
                return rows >= MinRows && (kind != api.Tools.Chart.ChartBuilder.Bar || rows <= api.Tools.Chart.ChartBuilder.MaxBars);
            });

    /// <summary>Kaldet af chartFunction med tallene fra dataFunction (from) og titlen og akserne fra svaret, også i en kodeblok, ellers null.</summary>
    public static AiToolCallDto? TryParseFrom(string text, string chartFunction, string dataFunction)
    {
        if (DocumentDraft.ParseObject(text) is not { } root)
        {
            return null;
        }

        var arguments = Labels(root);
        arguments["series"] = new[] { new Dictionary<string, object> { ["from"] = dataFunction } };
        return DocumentDraft.Call(chartFunction, arguments);
    }

    /// <summary>Kaldet af chartFunction med punkterne fra svaret, ellers null. Mindst ét punkt, og y er et tal.</summary>
    public static AiToolCallDto? TryParsePoints(string text, string chartFunction)
    {
        if (DocumentDraft.ParseObject(text) is not { } root ||
            !root.TryGetProperty("points", out var pointsElement) || pointsElement.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        var points = new List<object[]>();
        foreach (var item in pointsElement.EnumerateArray().Take(MaxPoints))
        {
            if (item.ValueKind != JsonValueKind.Object || !item.TryGetProperty("x", out var x) || !item.TryGetProperty("y", out var y) ||
                x.ValueKind is not (JsonValueKind.String or JsonValueKind.Number) || y.ValueKind != JsonValueKind.Number)
            {
                return null;
            }

            points.Add([x.Clone(), y.Clone()]);
        }

        if (points.Count == 0)
        {
            return null;
        }

        var arguments = Labels(root);
        arguments["series"] = new[] { new Dictionary<string, object> { ["points"] = points } };
        return DocumentDraft.Call(chartFunction, arguments);
    }

    // Titlen, enheden og aksen, når de er skrevet. Tomme tekster udelades.
    private static Dictionary<string, object> Labels(JsonElement root)
    {
        var arguments = new Dictionary<string, object>();
        foreach (var name in new[] { "title", "unit", "yLabel" })
        {
            if (root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(value.GetString()))
            {
                arguments[name] = value.GetString()!.Trim();
            }
        }

        return arguments;
    }
}
