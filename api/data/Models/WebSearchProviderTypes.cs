namespace api.Data.Models;

/// <summary>Typerne af søgetjenester til websøgning. En ny type er en ny service og en linje her.</summary>
public static class WebSearchProviderTypes
{
    public const string SearXng = "SearXng";

    public static readonly IReadOnlyList<string> All = [SearXng];

    /// <summary>Navnet, administratoren ser.</summary>
    public static string DisplayName(string type) => type switch
    {
        SearXng => "SearXNG",
        _ => type
    };
}
