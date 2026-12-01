using api.Data.Models;

namespace api.Managers.Conversations.Dtos;

public class AssistantStatusDto
{
    /// <summary>Assistentens navn fra brugerens indstillinger.</summary>
    public string AssistantName { get; set; } = string.Empty;

    /// <summary>Versionen af assistentens billede (ændres ved hver upload), eller null, når brugeren ikke har et.</summary>
    public string? AvatarVersion { get; set; }

    /// <summary>Brugerens tema i web.</summary>
    public AppTheme Theme { get; set; }

    public AssistantState State { get; set; }
    public string? ModelName { get; set; }
    public string? ServerName { get; set; }

    /// <summary>Adapterens visningsnavn, fx "Ollama".</summary>
    public string? ServerTypeName { get; set; }

    public ConnectionStatus? ServerStatus { get; set; }

    /// <summary>Statusjobbets besked. Kan indeholde serverens adresse og vises kun for administratorer.</summary>
    public string? ServerStatusMessage { get; set; }

    public DateTime? ServerCheckedAt { get; set; }
}
