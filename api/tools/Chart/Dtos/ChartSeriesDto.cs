namespace api.Tools.Chart.Dtos;

/// <summary>En serie i et diagram: et navn og punkterne som par <c>[x, y]</c> (step 95).</summary>
public class ChartSeriesDto
{
    public string Name { get; set; } = string.Empty;

    /// <summary>Punkterne som <c>[x, y]</c> i rækkefølge efter x (undtagen ved tekst på x, hvor rækkefølgen er den, der blev givet).</summary>
    public List<double[]> Points { get; set; } = [];
}
