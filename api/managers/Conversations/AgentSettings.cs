namespace api.Managers.Conversations;

/// <summary>
/// Indstillingerne for vurderingen (sektionen Agent, step 40). Enabled = false slår vurderingen og afslutningerne fra, så et svar kører som i step 39:
/// modellen får værktøjerne og vælger selv.
/// </summary>
public sealed record AgentSettings(bool Enabled, TimeSpan AssessTimeout, int AssessMaxTokens)
{
    public static AgentSettings From(IConfiguration configuration) => new(
        !bool.TryParse(configuration["Agent:Enabled"], out var enabled) || enabled,
        TimeSpan.FromSeconds(Positive(configuration, "Agent:AssessTimeoutSeconds", 20)),
        Positive(configuration, "Agent:AssessMaxTokens", 150));

    private static int Positive(IConfiguration configuration, string key, int fallback) =>
        int.TryParse(configuration[key], out var value) && value > 0 ? value : fallback;
}
