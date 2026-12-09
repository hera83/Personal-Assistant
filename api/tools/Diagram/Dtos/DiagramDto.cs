namespace api.Tools.Diagram.Dtos;

/// <summary>
/// Et procesdiagram, som chatten viser (step 98). Det er det, værktøjet sender som <c>display</c> sammen med resultatet, og det gemmes på svaret, så
/// historikken viser det igen. Modellen ser det aldrig: den får kun <see cref="ShownDiagramDto"/>. <c>Type</c> er altid <c>diagram</c>, så klienten kan
/// kende det fra diagrammerne over tal (<c>chart</c>).
/// </summary>
public class DiagramDto
{
    /// <summary>Altid <c>diagram</c>. Klienten vælger visningen ud fra den.</summary>
    public string Type { get; set; } = DiagramBuilder.DisplayType;

    public string Title { get; set; } = string.Empty;

    /// <summary><c>flowchart</c>, <c>sequence</c>, <c>state</c>, <c>class</c>, <c>er</c>, <c>journey</c>, <c>gantt</c>, <c>mindmap</c>, <c>timeline</c>, <c>gitgraph</c> eller <c>requirement</c>.</summary>
    public string Kind { get; set; } = string.Empty;

    /// <summary>Slagsen på dansk (»Flowdiagram«), så klienten ikke skal kende dem alle.</summary>
    public string KindLabel { get; set; } = string.Empty;

    /// <summary>Mermaid-koden, renset og tjekket af <see cref="DiagramBuilder"/>. Browseren tegner den (step 99).</summary>
    public string Code { get; set; } = string.Empty;
}
