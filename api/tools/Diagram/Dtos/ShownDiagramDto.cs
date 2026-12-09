namespace api.Tools.Diagram.Dtos;

/// <summary>Det, modellen får at vide, når et procesdiagram er vist (step 98). Koden er ikke med: brugeren ser diagrammet i chatten.</summary>
public class ShownDiagramDto
{
    public bool Shown { get; set; } = true;
    public string Title { get; set; } = string.Empty;
    public string Kind { get; set; } = string.Empty;

    /// <summary>Antal linjer i koden, så modellen kan sige noget om størrelsen.</summary>
    public int Lines { get; set; }

    /// <summary>Det, modellen skal sige til brugeren: at der er et diagram, at det ikke læses op, og at koden ikke skal gentages (step 98).</summary>
    public string Message { get; set; } = string.Empty;
}
