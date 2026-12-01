namespace web.Services.AssistantApi.Dtos.Memory;

/// <summary>Kategorierne og statusserne, som api skriver dem.</summary>
public static class MemoryCategories
{
    public const string People = "People";
    public const string Projects = "Projects";
    public const string Preferences = "Preferences";
    public const string Other = "Other";

    public const string Approved = "Approved";
    public const string Suggested = "Suggested";

    public static readonly string[] All = [People, Projects, Preferences, Other];
}
