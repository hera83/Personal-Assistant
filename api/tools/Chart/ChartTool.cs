using System.ComponentModel;
using System.Text.Json;
using System.Text.Json.Serialization;
using api.Tools.Chart.Dtos;
using Microsoft.Extensions.AI;

namespace api.Tools.Chart;

/// <summary>
/// Vis diagram (step 95): assistenten viser et linje-, punkt- eller søjlediagram i chatten ud fra tal, den har, fx blodsukkeret over en dag. Diagrammet
/// bliver kun vist og læses aldrig op: modellen får et kort svar, der siger, at det er vist, og skal bare sige, at der er et diagram, og fortsætte.
/// Tallene går til chatten som <c>display</c> sammen med resultatet (<see cref="ToolContext.Display"/>) og gemmes på svaret. Modellen skriver enten
/// punkterne selv eller tager dem fra et tidligere kald af en funktion (<c>from</c>), så den ikke skal skrive hundredvis af tal af (step 83).
/// Ændrer intet (Effect = Read), så den kører uden at spørge.
/// </summary>
public class ChartTool(TimeProvider time) : ITool
{
    public const string Title = "Vis diagram";
    public const string ToolName = "chart";

    /// <summary>Funktionen til modellen. Samtalen kender navnet til tilsynet og til valget af funktioner.</summary>
    public const string FunctionName = "show_chart";

    private static readonly JsonSerializerOptions DisplayJson = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private IReadOnlyList<AIFunction>? _functions;

    public string Name => ToolName;
    public string DisplayName => Title;
    public string Description => "Viser et diagram i chatten ud fra tal, assistenten har: linje, punkter eller søjler. Diagrammet vises kun og læses ikke op.";
    public ToolEffect Effect => ToolEffect.Read;
    public bool ReturnsExternalContent => false;

    public IReadOnlyList<AIFunction> Functions => _functions ??=
    [
        AIFunctionFactory.Create(ShowChart, FunctionName,
            "Shows a chart over numbers in the chat: line, scatter (points) or bar. Use it when the user asks for a diagram, graph, curve or chart of numbers. " +
            "A flow, a process or another diagram that is not numbers is show_diagram. " +
            "This call is the only way to show a chart: a text that says there is a diagram shows nothing, so say that there is a diagram only after " +
            "this function has answered. It is only shown, never read aloud: then say that there is a diagram, and go on. " +
            "series is a list of {name, points: [[x, y], ...]}. x is a time like 2026-12-09T08:00 (Z or an offset is converted to Danish time), " +
            "a number or a text, and y is a number. For many points do not write them: use {name, from: the function you called earlier} to take " +
            "them from that function's last result (x and y are the time field and the value field, found automatically when you leave them out).")
    ];

    public string? DescribeCall(string function, JsonElement arguments)
    {
        var title = arguments.ValueKind == JsonValueKind.Object && arguments.TryGetProperty("title", out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()?.Trim()
            : null;
        return string.IsNullOrEmpty(title) ? "Vis et diagram" : $"Vis diagrammet »{title}«";
    }

    private ShownChartDto ShowChart(
        AIFunctionArguments arguments,
        [Description("The series: [{name, points: [[x, y], ...]}] or [{name, from, x, y}]. x is a time, a number or a text, and y is a number.")] JsonElement series,
        [Description("A short title, e.g. \"Mollys blodsukker\".")] string? title = null,
        [Description("line (default), scatter for points, or bar.")] string? type = null,
        [Description("Label for the x axis, e.g. \"Tid\".")] string? xLabel = null,
        [Description("Label for the y axis, e.g. \"Blodsukker\".")] string? yLabel = null,
        [Description("The unit of y, e.g. \"mmol/L\".")] string? unit = null)
    {
        var context = ToolContext.From(arguments);
        // Step 97: sagde brugeren selv, hvilken slags diagram det skal være (»punktdiagram«), er det den, ikke modellens valg eller standarden.
        var built = ChartBuilder.Build(title, context.ChartKind ?? type, series, xLabel, yLabel, unit, time.LocalTimeZone, context.EarlierResult);
        context.Display = JsonSerializer.SerializeToElement(built.Chart, DisplayJson);

        var message = $"Diagrammet »{built.Chart.Title}« er vist for brugeren i chatten. Sig kun kort, at der er et diagram, og læs ikke tallene op. " +
                      "Fortsæt med resten af opgaven.";
        if (built.Chart.Downsampled)
        {
            message += $" Diagrammet viser højst {ChartBuilder.MaxPointsPerSeries} punkter pr. serie, med de højeste og laveste værdier. Tallene nedenfor er regnet over alle punkter.";
        }

        if (built.SkippedPoints > 0)
        {
            message += $" {built.SkippedPoints} rækker uden et tal er ikke med.";
        }

        return new ShownChartDto
        {
            Title = built.Chart.Title,
            Kind = built.Chart.Kind,
            Series = built.Stats.Select(x => new ShownSeriesDto
            {
                Name = x.Name,
                Points = x.Points,
                Min = x.Min,
                Max = x.Max,
                Average = x.Average,
                From = x.From,
                To = x.To
            }).ToList(),
            Downsampled = built.Chart.Downsampled,
            SkippedPoints = built.SkippedPoints,
            Message = message
        };
    }
}
