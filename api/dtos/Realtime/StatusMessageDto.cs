namespace api.Dtos.Realtime;

/// <summary>Svar på warmup: om assistenten er klar til at svare.</summary>
public class StatusMessageDto
{
    public string Type { get; set; } = RealtimeMessageTypes.Status;

    /// <summary>ready, no_model eller server_inactive.</summary>
    public string State { get; set; } = string.Empty;

    public string? Model { get; set; }

    /// <summary>Sekunder, det tog at indlæse modellen, når den blev indlæst nu.</summary>
    public double? LoadSeconds { get; set; }
}
