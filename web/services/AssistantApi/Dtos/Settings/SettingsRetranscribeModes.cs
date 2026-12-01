namespace web.Services.AssistantApi.Dtos.Settings;

/// <summary>Værdierne for Transskribér igen efter møder i api (step 16).</summary>
public static class SettingsRetranscribeModes
{
    public const string Always = "Always";
    public const string Ask = "Ask";
    public const string Never = "Never";

    public static readonly string[] All = [Always, Ask, Never];
}
