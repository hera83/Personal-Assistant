namespace api.Data.Models;

/// <summary>Rollerne i en samtale, som de gemmes i ConversationMessages og sendes til sprogmodellen.</summary>
public static class ConversationRoles
{
    public const string User = "user";
    public const string Assistant = "assistant";

    /// <summary>Kun i prompten (Soul, navn, dato og tid). Gemmes ikke.</summary>
    public const string System = "system";

    /// <summary>Kun i prompten: et funktionssvar til modellen i et svar med værktøjer. Gemmes ikke.</summary>
    public const string Tool = "tool";
}
