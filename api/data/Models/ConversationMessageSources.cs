namespace api.Data.Models;

/// <summary>Hvor brugerens besked kom fra (ConversationMessage.Source). null betyder skrevet.</summary>
public static class ConversationMessageSources
{
    /// <summary>Sagt med tale ind. Kun teksten gemmes, aldrig lyden (step 12).</summary>
    public const string Voice = "voice";
}
