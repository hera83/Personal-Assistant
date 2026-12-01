namespace api.Managers.Conversations.Dtos;

public class WarmUpResultDto
{
    public WarmUpOutcome Outcome { get; set; }
    public string? ModelName { get; set; }
    public double? Seconds { get; set; }

    /// <summary>Failed: serverens fejlbesked (til administratorer).</summary>
    public string? Error { get; set; }
}
