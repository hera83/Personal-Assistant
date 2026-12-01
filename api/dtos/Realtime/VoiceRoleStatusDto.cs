namespace api.Dtos.Realtime;

/// <summary>Én rolles tilstand i voice_status.</summary>
public class VoiceRoleStatusDto
{
    /// <summary>ready, no_model, server_inactive eller failed.</summary>
    public string State { get; set; } = string.Empty;

    public string? Model { get; set; }

    /// <summary>Sekunder, det tog at indlæse modellen, når den blev indlæst nu.</summary>
    public double? LoadSeconds { get; set; }

    /// <summary>failed: serverens besked. Kun til administratorer.</summary>
    public string? Detail { get; set; }
}
