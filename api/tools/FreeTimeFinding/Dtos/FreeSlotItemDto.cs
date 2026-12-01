namespace api.Tools.FreeTimeFinding.Dtos;

/// <summary>En ledig periode i dansk tid.</summary>
public class FreeSlotItemDto
{
    /// <summary>YYYY-MM-DD.</summary>
    public string Date { get; set; } = string.Empty;

    public string Weekday { get; set; } = string.Empty;

    /// <summary>HH:mm.</summary>
    public string Start { get; set; } = string.Empty;

    public string End { get; set; } = string.Empty;
    public int Minutes { get; set; }
}
