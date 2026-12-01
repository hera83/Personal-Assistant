using System.Data;
using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;

namespace tale.Controllers;

public partial class MeasurementsController
{
    private const string AssistantSystem =
        "Du er en dansk personlig assistent. Svar altid på dansk, kort og præcist, som om svaret bliver læst højt.";

    /// <summary>10 faste danske opgaver. Svarene gemmes, så kvaliteten kan vurderes bagefter.</summary>
    private static readonly (string Id, string Prompt)[] ChatTasks =
    [
        ("opsummering", "Opsummer i to sætninger: Kommunen har besluttet at bygge en ny skole i den nordlige bydel. Byggeriet starter til foråret og forventes færdigt i 2028. Skolen får plads til 600 elever og bliver bygget i træ for at spare CO2. Nogle naboer er bekymrede for trafikken omkring skolen."),
        ("mail", "Skriv en kort og venlig mail til min kollega Peter om, at vores møde på torsdag skal flyttes til fredag klokken 10."),
        ("forklaring", "Forklar kort forskellen på en andelsbolig og en ejerbolig."),
        ("indkoeb", "Lav en indkøbsliste til frikadeller med kartofler og brun sovs til fire personer."),
        ("fakta", "Hvad er hovedstaden i Norge, og omkring hvor mange indbyggere har den?"),
        ("regning", "Et møde starter klokken 13.45 og varer 1 time og 50 minutter. Hvornår slutter det?"),
        ("omskrivning", "Omskriv til hverdagssprog: I henhold til gældende bestemmelser skal ansøgningen være modtaget senest ved udgangen af indeværende måned."),
        ("opgaver", "Find opgaverne i referatet og skriv dem som en liste med ansvarlig og frist: Anna sender budgettet til ledelsen inden fredag. Bo booker lokale til workshoppen i næste uge. Vi venter med beslutningen om nyt CRM-system til januar."),
        ("stemme", "Hvad skal jeg huske at pakke til en uges ferie i Spanien? Svar i højst to sætninger."),
        ("instruks", "Svar kun med ja eller nej: Er 17 et primtal?")
    ];

    /// <summary>Punkt 4: samtalemodellerne på dansk: tid til første token, tid til første hele sætning, tokens/s og svarene.</summary>
    [HttpPost]
    public async Task<JsonObject> Chat(string? models = null, CancellationToken cancellationToken = default)
    {
        var run = results.Start("chat");
        run.Note("psBefore", await PsNodeAsync(cancellationToken));
        var answers = new JsonObject();
        var summary = new JsonObject();
        foreach (var model in models?.Split(',') ?? ChatModels)
        {
            var caps = await ollama.CapabilitiesAsync(model, cancellationToken);
            await ollama.ChatAsync(ChatBody(model, caps, "Sig hej.", 4), cancellationToken); // opvarmning
            var firstTokens = new List<double>();
            var firstSentences = new List<double>();
            var speeds = new List<double>();
            var modelAnswers = new JsonObject();
            foreach (var (id, prompt) in ChatTasks)
            {
                var r = await ollama.ChatStreamAsync(ChatBody(model, caps, prompt, 500, system: AssistantSystem), cancellationToken);
                if (r.Ok)
                {
                    firstTokens.Add(r.FirstTokenSeconds ?? r.WallSeconds);
                    firstSentences.Add(r.FirstSentenceSeconds ?? r.WallSeconds);
                    speeds.Add(r.TokensPerSecond);
                }

                modelAnswers[id] = r.Ok ? r.Content : "FEJL: " + r.Error;
                run.Row(new()
                {
                    ["model"] = model,
                    ["task"] = id,
                    ["firstTokenS"] = r.FirstTokenSeconds,
                    ["firstSentenceS"] = r.FirstSentenceSeconds,
                    ["wallS"] = r.WallSeconds,
                    ["promptTokens"] = r.PromptTokens,
                    ["evalTokens"] = r.EvalTokens,
                    ["tokensPerS"] = r.TokensPerSecond,
                    ["answer"] = r.Content,
                    ["error"] = r.Error
                });
            }

            answers[model] = modelAnswers;
            summary[model] = new JsonObject
            {
                ["medianFirstTokenS"] = Math.Round(Median(firstTokens), 2),
                ["p90FirstTokenS"] = Math.Round(Percentile(firstTokens, 0.9), 2),
                ["medianFirstSentenceS"] = Math.Round(Median(firstSentences), 2),
                ["p90FirstSentenceS"] = Math.Round(Percentile(firstSentences, 0.9), 2),
                ["medianTokensPerS"] = Math.Round(Median(speeds), 1)
            };
            await ollama.UnloadAsync(model, cancellationToken);
        }

        run.Note("summary", summary);
        run.Note("answers", answers);
        run.Note("psAfter", await PsNodeAsync(cancellationToken));
        return run.Save();
    }

    private static readonly JsonArray ToolDefinitions =
    [
        new JsonObject
        {
            ["type"] = "function",
            ["function"] = new JsonObject
            {
                ["name"] = "get_current_time",
                ["description"] = "Returnerer den aktuelle dato, ugedag og det aktuelle klokkeslæt i Danmark.",
                ["parameters"] = new JsonObject { ["type"] = "object", ["properties"] = new JsonObject(), ["required"] = new JsonArray() }
            }
        },
        new JsonObject
        {
            ["type"] = "function",
            ["function"] = new JsonObject
            {
                ["name"] = "calculate",
                ["description"] = "Regner et matematisk udtryk ud, fx 17*23 eller 2340*0.15. Brug altid værktøjet, når der skal regnes.",
                ["parameters"] = new JsonObject
                {
                    ["type"] = "object",
                    ["properties"] = new JsonObject { ["expression"] = new JsonObject { ["type"] = "string", ["description"] = "Udtrykket med tal, + - * / og parenteser." } },
                    ["required"] = new JsonArray("expression")
                }
            }
        }
    ];

    private static readonly (string Prompt, string? Tool, string? Expect)[] ToolTasks =
    [
        ("Hvad er klokken nu?", "get_current_time", "TIME"),
        ("Hvad er 17 gange 23?", "calculate", "391"),
        ("Hvor meget er 15 procent af 2.340 kroner?", "calculate", "351"),
        ("Hvilken ugedag er det i dag?", "get_current_time", "WEEKDAY"),
        ("Hvad koster en vare til 1.249 kroner med 25 procent rabat?", "calculate", "936"),
        ("Fortæl mig en kort vittighed.", null, null),
        ("Hvad er hovedstaden i Norge?", null, "oslo")
    ];

    /// <summary>Punkt 4: værktøjskald (tid og lommeregner): vælger modellen det rigtige værktøj, og bliver svaret rigtigt?</summary>
    [HttpPost]
    public async Task<JsonObject> Tools(string? models = null, int rounds = 2, CancellationToken cancellationToken = default)
    {
        var run = results.Start("tools");
        run.Note("psBefore", await PsNodeAsync(cancellationToken));
        var summary = new JsonObject();
        var culture = CultureInfo.GetCultureInfo("da-DK");
        foreach (var model in models?.Split(',') ?? ChatModels)
        {
            var caps = await ollama.CapabilitiesAsync(model, cancellationToken);
            await ollama.ChatAsync(ChatBody(model, caps, "Sig hej.", 4), cancellationToken); // opvarmning
            int rightTool = 0, rightAnswer = 0, total = 0;
            var firstCall = new List<double>();
            for (var round = 0; round < rounds; round++)
            foreach (var (prompt, tool, expect) in ToolTasks)
            {
                total++;
                var now = DateTime.Now;
                var body = ChatBody(model, caps, prompt, 300, system: AssistantSystem + " Brug værktøjerne, når du skal kende tiden eller regne noget ud.");
                body["tools"] = ToolDefinitions.DeepClone();
                var first = await ollama.ChatAsync(body, cancellationToken);
                firstCall.Add(first.WallSeconds);
                var called = first.ToolCalls?.FirstOrDefault()?["function"]?["name"]?.GetValue<string>();
                var final = first;
                string? toolResult = null;
                if (first.ToolCalls is { Count: > 0 })
                {
                    var messages = body["messages"]!.AsArray();
                    messages.Add(new JsonObject { ["role"] = "assistant", ["content"] = first.Content, ["tool_calls"] = first.ToolCalls.DeepClone() });
                    foreach (var call in first.ToolCalls)
                    {
                        var name = call!["function"]!["name"]!.GetValue<string>();
                        toolResult = name switch
                        {
                            "get_current_time" => now.ToString("dddd 'den' d. MMMM yyyy', klokken' HH.mm", culture),
                            "calculate" => Calculate(call["function"]!["arguments"]?["expression"]?.ToString()),
                            _ => "Ukendt værktøj."
                        };
                        messages.Add(new JsonObject { ["role"] = "tool", ["tool_name"] = name, ["content"] = toolResult });
                    }

                    final = await ollama.ChatAsync(body, cancellationToken);
                }

                var toolOk = called == tool;
                var expectText = expect switch
                {
                    "TIME" => now.ToString("HH", culture),
                    "WEEKDAY" => now.ToString("dddd", culture),
                    _ => expect
                };
                var answerOk = expectText is null || final.Content.Contains(expectText, StringComparison.OrdinalIgnoreCase)
                    || final.Content.Replace(".", string.Empty).Contains(expectText, StringComparison.OrdinalIgnoreCase);
                if (toolOk) rightTool++;
                if (toolOk && answerOk) rightAnswer++;
                run.Row(new()
                {
                    ["model"] = model,
                    ["round"] = round + 1,
                    ["prompt"] = prompt,
                    ["expectedTool"] = tool ?? "ingen",
                    ["calledTool"] = called ?? "ingen",
                    ["arguments"] = first.ToolCalls?.FirstOrDefault()?["function"]?["arguments"]?.ToJsonString(),
                    ["toolResult"] = toolResult,
                    ["answer"] = final.Content,
                    ["answerOk"] = answerOk,
                    ["firstCallS"] = first.WallSeconds,
                    ["totalS"] = first.WallSeconds + (ReferenceEquals(final, first) ? 0 : final.WallSeconds),
                    ["error"] = first.Error ?? final.Error
                });
            }

            summary[model] = new JsonObject
            {
                ["rightTool"] = $"{rightTool}/{total}",
                ["rightToolAndAnswer"] = $"{rightAnswer}/{total}",
                ["medianFirstCallS"] = Math.Round(Median(firstCall), 2)
            };
            await ollama.UnloadAsync(model, cancellationToken);
        }

        run.Note("summary", summary);
        run.Note("psAfter", await PsNodeAsync(cancellationToken));
        return run.Save();
    }

    private static string Calculate(string? expression)
    {
        if (string.IsNullOrWhiteSpace(expression)) return "Fejl: intet udtryk.";
        var e = expression.Replace(",", ".").Replace("%", "/100").Replace("×", "*").Replace("x", "*");
        if (!Regex.IsMatch(e, @"^[0-9+\-*/(). ]+$")) return $"Fejl: udtrykket '{expression}' indeholder ugyldige tegn.";
        try
        {
            var value = Convert.ToDouble(new DataTable().Compute(e, null), CultureInfo.InvariantCulture);
            return value.ToString("0.##", CultureInfo.GetCultureInfo("da-DK"));
        }
        catch (Exception ex) when (ex is EvaluateException or SyntaxErrorException or InvalidCastException or DivideByZeroException)
        {
            return $"Fejl: {ex.Message}";
        }
    }
}
