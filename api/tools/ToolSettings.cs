namespace api.Tools;

/// <summary>Grænserne for værktøjsløkken fra sektionen Tools (tools.md regel 10 og 13).</summary>
public sealed record ToolSettings(int MaxCallsPerAnswer, TimeSpan Timeout, int MaxResultChars, TimeSpan ConfirmationTimeout, int MaxNudgesPerAnswer = 2)
{
    public static ToolSettings From(IConfiguration configuration) => new(
        Positive(configuration, "Tools:MaxCallsPerAnswer", 8),
        TimeSpan.FromSeconds(Positive(configuration, "Tools:TimeoutSeconds", 30)),
        Positive(configuration, "Tools:MaxResultChars", 8000),
        TimeSpan.FromSeconds(Positive(configuration, "Tools:ConfirmationTimeoutSeconds", 300)),
        NonNegative(configuration, "Tools:MaxNudgesPerAnswer", 2));

    /// <summary>0 slår tilsynet fra (step 35).</summary>
    private static int NonNegative(IConfiguration configuration, string key, int fallback) =>
        int.TryParse(configuration[key], out var value) && value >= 0 ? value : fallback;

    private static int Positive(IConfiguration configuration, string key, int fallback) =>
        int.TryParse(configuration[key], out var value) && value > 0 ? value : fallback;
}
