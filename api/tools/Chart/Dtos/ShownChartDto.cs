namespace api.Tools.Chart.Dtos;

/// <summary>Det, modellen får at vide, når et diagram er vist (step 95). Tallene til diagrammet er ikke med: brugeren ser dem i chatten.</summary>
public class ShownChartDto
{
    public bool Shown { get; set; } = true;
    public string Title { get; set; } = string.Empty;
    public string Kind { get; set; } = string.Empty;
    public List<ShownSeriesDto> Series { get; set; } = [];

    /// <summary>Sand, når en serie var for lang og blev gjort kortere i diagrammet. Tallene nedenfor er regnet over alle punkter.</summary>
    public bool Downsampled { get; set; }

    /// <summary>Rækker fra et tidligere kald, der ikke havde et tal på y (eller en x-værdi), og som derfor ikke er med.</summary>
    public int SkippedPoints { get; set; }

    /// <summary>Det, modellen skal sige til brugeren: at der er et diagram, og at det ikke læses op (step 95).</summary>
    public string Message { get; set; } = string.Empty;
}

/// <summary>Én serie i det viste diagram, så modellen kan sige noget kort om den (højeste og laveste værdi).</summary>
public class ShownSeriesDto
{
    public string Name { get; set; } = string.Empty;
    public int Points { get; set; }
    public double Min { get; set; }
    public double Max { get; set; }
    public double Average { get; set; }

    /// <summary>Første og sidste x som tekst: dansk tid (YYYY-MM-DDTHH:mm), tallet eller teksten.</summary>
    public string From { get; set; } = string.Empty;

    public string To { get; set; } = string.Empty;
}
