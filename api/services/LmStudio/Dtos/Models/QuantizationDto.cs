namespace api.Services.LmStudio.Dtos.Models;

public class QuantizationDto
{
    /// <summary>Fx "Q4_K_M" eller "F16".</summary>
    public string? Name { get; set; }

    public double? BitsPerWeight { get; set; }
}
