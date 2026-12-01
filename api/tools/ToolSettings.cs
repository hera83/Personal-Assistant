namespace api.Tools;

/// <summary>Grænserne for værktøjsløkken fra sektionen Tools (tools.md regel 10 og 13).</summary>
public sealed record ToolSettings(int MaxCallsPerAnswer, TimeSpan Timeout, int MaxResultChars, TimeSpan ConfirmationTimeout)
{
    public static ToolSettings From(IConfiguration configuration) => new(
        Positive(configuration, "Tools:MaxCallsPerAnswer", 8),
        TimeSpan.FromSeconds(Positive(configuration, "Tools:TimeoutSeconds", 30)),
        Positive(configuration, "Tools:MaxResultChars", 8000),
        TimeSpan.FromSeconds(Positive(configuration, "Tools:ConfirmationTimeoutSeconds", 300)));

    private static int Positive(IConfiguration configuration, string key, int fallback) =>
        int.TryParse(configuration[key], out var value) && value > 0 ? value : fallback;
}
