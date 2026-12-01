namespace web.Services.AssistantApi.Dtos.Assistant;

/// <summary>Svaret fra GET Assistant/GetStatus.</summary>
public class AssistantStatusDto
{
    public string AssistantName { get; set; } = string.Empty;

    /// <summary>Versionen af assistentens billede, eller null, når brugeren ikke har et.</summary>
    public string? AvatarVersion { get; set; }

    /// <summary>Brugerens tema: System, Light eller Dark (SettingsThemes).</summary>
    public string Theme { get; set; } = string.Empty;

    /// <summary>Ready, NoModel, ServerInactive eller ServerError (AssistantStates).</summary>
    public string State { get; set; } = string.Empty;

    public string? Model { get; set; }
    public string? ServerName { get; set; }

    /// <summary>Servertypens visningsnavn, fx Ollama.</summary>
    public string? ServerType { get; set; }

    public string? ServerStatus { get; set; }

    /// <summary>Statusjobbets besked. Kun til administratorer.</summary>
    public string? ServerStatusMessage { get; set; }

    public DateTime? ServerCheckedAt { get; set; }
}
