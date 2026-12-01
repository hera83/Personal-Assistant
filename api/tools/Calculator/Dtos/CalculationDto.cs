namespace api.Tools.Calculator.Dtos;

public class CalculationDto
{
    public string Expression { get; set; } = string.Empty;
    public decimal Result { get; set; }

    /// <summary>Resultatet på dansk, fx "1.234,5".</summary>
    public string Text { get; set; } = string.Empty;
}
