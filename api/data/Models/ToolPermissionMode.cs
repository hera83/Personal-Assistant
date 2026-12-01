namespace api.Data.Models;

/// <summary>En brugers tilladelse til et værktøj (tools.md regel 8). Gemmes som tekst.</summary>
public enum ToolPermissionMode
{
    /// <summary>Tillad automatisk.</summary>
    Allow,

    /// <summary>Spørg altid.</summary>
    Ask,

    /// <summary>Slået fra.</summary>
    Off
}
