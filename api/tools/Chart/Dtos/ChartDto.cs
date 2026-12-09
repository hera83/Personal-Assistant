namespace api.Tools.Chart.Dtos;

/// <summary>
/// Et diagram, som chatten viser (step 95). Det er det, værktøjet sender som <c>display</c> sammen med resultatet, og det gemmes på svaret, så
/// historikken viser det igen. Modellen ser det aldrig: den får kun <see cref="ShownChartDto"/>. En tom <c>Type</c> findes ikke: den er altid
/// <c>chart</c>, så en klient kan kende det blandt andre visninger.
/// </summary>
public class ChartDto
{
    /// <summary>Altid <c>chart</c>. Klienten vælger visningen ud fra den.</summary>
    public string Type { get; set; } = ChartBuilder.DisplayType;

    public string Title { get; set; } = string.Empty;

    /// <summary><c>line</c>, <c>scatter</c> eller <c>bar</c>.</summary>
    public string Kind { get; set; } = ChartBuilder.Line;

    /// <summary>
    /// Hvad x er: <c>time</c> (x er millisekunder siden 1970-01-01 UTC, vises i <see cref="TimeZone"/>), <c>number</c> eller <c>text</c> (x er et
    /// nummer i <see cref="Categories"/>).
    /// </summary>
    public string XKind { get; set; } = ChartBuilder.XNumber;

    /// <summary>Sand, når alle tidspunkter er midnat i dansk tid, så aksen kun viser datoer.</summary>
    public bool XDateOnly { get; set; }

    public string? XLabel { get; set; }
    public string? YLabel { get; set; }

    /// <summary>Enheden på y, fx "mmol/L". Vises på aksen og i tallene.</summary>
    public string? Unit { get; set; }

    /// <summary>Tidszonen, tidspunkterne vises i (IANA, fx <c>Europe/Copenhagen</c>), eller null, hvis den ikke kendes.</summary>
    public string? TimeZone { get; set; }

    /// <summary>Navnene på x-aksen, når <see cref="XKind"/> er <c>text</c>. x i et punkt er indekset heri.</summary>
    public List<string> Categories { get; set; } = [];

    public List<ChartSeriesDto> Series { get; set; } = [];

    /// <summary>Antal punkter, der blev givet, før et langt diagram blev gjort kortere (<see cref="Downsampled"/>).</summary>
    public int TotalPoints { get; set; }

    /// <summary>Sand, når en serie havde flere punkter end højst 600 og blev gjort kortere. Det højeste og laveste punkt bliver stående.</summary>
    public bool Downsampled { get; set; }
}
