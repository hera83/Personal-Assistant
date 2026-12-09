using System.ComponentModel;
using System.Text.Json;
using System.Text.Json.Serialization;
using api.Tools.Diagram.Dtos;
using Microsoft.Extensions.AI;

namespace api.Tools.Diagram;

/// <summary>
/// Vis procesdiagram (step 98): assistenten viser et flowdiagram, sekvensdiagram, tilstandsdiagram og lignende i chatten, skrevet som Mermaid. Det
/// bliver kun vist og læses aldrig op: modellen får et kort svar, der siger, at det er vist, og skal bare sige, at der er et diagram, og fortsætte.
/// Koden går til chatten som <c>display</c> sammen med resultatet (<see cref="ToolContext.Display"/>) og gemmes på svaret, og browseren tegner den
/// (step 99). Flere diagrammer er flere kald. Diagrammer over tal er <see cref="Chart.ChartTool"/>. Ændrer intet (Effect = Read), så den kører
/// uden at spørge.
/// </summary>
public class DiagramTool : ITool
{
    public const string Title = "Vis procesdiagram";
    public const string ToolName = "diagram";

    /// <summary>Funktionen til modellen. Samtalen kender navnet til tilsynet og til valget af funktioner.</summary>
    public const string FunctionName = "show_diagram";

    private static readonly JsonSerializerOptions DisplayJson = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private IReadOnlyList<AIFunction>? _functions;

    public string Name => ToolName;
    public string DisplayName => Title;
    public string Description => "Viser et procesdiagram i chatten: flow, sekvens, tilstande, klasser, tidsplan eller tankekort, skrevet som Mermaid. Diagrammet vises kun og læses ikke op.";
    public ToolEffect Effect => ToolEffect.Read;
    public bool ReturnsExternalContent => false;

    public IReadOnlyList<AIFunction> Functions => _functions ??=
    [
        AIFunctionFactory.Create(ShowDiagram, FunctionName,
            "Shows a process diagram in the chat, written as Mermaid: flowchart, sequence diagram, state diagram, class diagram, ER diagram, gantt, mindmap or " +
            "timeline. Use it when the user asks for a flow, a process, the steps of something, a sequence or an organisation chart as a diagram. " +
            "This call is the only way to show it: a text that says there is a diagram, or Mermaid code written in the answer, shows nothing. It is only shown, " +
            "never read aloud: then say that there is a diagram, and go on. One call per diagram. For numbers use show_chart. " +
            "code starts with flowchart TD (or LR), sequenceDiagram, stateDiagram-v2 and so on, one node or arrow per line. Put every text in double quotes: " +
            "A[\"Create reminder (push)\"] --> B{\"Done?\"}. Node ids are short words without spaces.")
    ];

    public string? DescribeCall(string function, JsonElement arguments)
    {
        var title = arguments.ValueKind == JsonValueKind.Object && arguments.TryGetProperty("title", out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()?.Trim()
            : null;
        return string.IsNullOrEmpty(title) ? "Vis et procesdiagram" : $"Vis procesdiagrammet »{title}«";
    }

    private ShownDiagramDto ShowDiagram(
        AIFunctionArguments arguments,
        [Description("The Mermaid code, e.g. flowchart TD\\n  A[\"Start\"] --> B[\"End\"]. No markdown fence and no other text.")] string code,
        [Description("A short title you make up from what the diagram shows, e.g. \"How a reminder is created\". Never ask the user for it.")] string? title = null)
    {
        var context = ToolContext.From(arguments);
        var built = DiagramBuilder.Build(title, code);
        context.Display = JsonSerializer.SerializeToElement(built.Diagram, DisplayJson);

        return new ShownDiagramDto
        {
            Title = built.Diagram.Title,
            Kind = built.Diagram.KindLabel,
            Lines = built.Lines,
            // Step 100: målingen viste et svar uden ordet diagram (»Er der noget andet, jeg kan hjælpe med?«), når beskeden kun sagde »sig kort, at der er et
            // diagram«. Svaret er derfor sagt i en sætning, modellen kan skrive af.
            Message = $"Procesdiagrammet »{built.Diagram.Title}« er vist for brugeren i chatten. Skal der vises flere diagrammer, så kald show_diagram igen til hvert, " +
                      $"før du svarer. Ellers er dit svar nu én kort sætning, der siger, at der er et diagram, fx »Der er et diagram: {built.Diagram.Title}.«. " +
                      "Læs hverken koden eller trinene op."
        };
    }
}
