namespace api.Dtos.Assistant;

public class GetStatusAssistantResponseDto
{
    /// <summary>Assistentens navn fra brugerens indstillinger.</summary>
    public string AssistantName { get; set; } = string.Empty;

    /// <summary>Versionen af assistentens billede (ændres ved hver upload), eller null, når brugeren ikke har et. Billedet hentes med GET Settings/GetAvatar.</summary>
    public string? AvatarVersion { get; set; }

    /// <summary>Brugerens tema: System, Light eller Dark.</summary>
    public string Theme { get; set; } = string.Empty;

    /// <summary>Ready, NoModel (rollen Samtale har ingen model), ServerInactive (serveren er slået fra) eller ServerError (statusjobbet kunne ikke nå serveren).</summary>
    public string State { get; set; } = string.Empty;

    /// <summary>Modellen til rollen Samtale.</summary>
    public string? Model { get; set; }

    public string? ServerName { get; set; }

    /// <summary>Servertypens visningsnavn, fx Ollama eller OpenAI-kompatibel.</summary>
    public string? ServerType { get; set; }

    /// <summary>Statusjobbets seneste resultat: Unknown, Ok eller Error.</summary>
    public string? ServerStatus { get; set; }

    /// <summary>Statusjobbets besked. Kun til administratorer, fordi den kan indeholde serverens adresse.</summary>
    public string? ServerStatusMessage { get; set; }

    public DateTime? ServerCheckedAt { get; set; }
}
