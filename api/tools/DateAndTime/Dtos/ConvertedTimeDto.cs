namespace api.Tools.DateAndTime.Dtos;

public class ConvertedTimeDto
{
    /// <summary>Tidspunktet i den første tidszone med forskydning.</summary>
    public string From { get; set; } = string.Empty;

    /// <summary>Tidspunktet i den anden tidszone med forskydning.</summary>
    public string To { get; set; } = string.Empty;

    public string FromTimeZone { get; set; } = string.Empty;
    public string ToTimeZone { get; set; } = string.Empty;

    /// <summary>Tidspunktet findes to gange (når uret stilles tilbage). Så er det tolket som normaltid.</summary>
    public bool Ambiguous { get; set; }
}
