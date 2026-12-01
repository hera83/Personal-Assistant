namespace web.ViewModels.Connection;

public class StatusConnectionViewModel
{
    public bool Connected { get; set; }

    /// <summary>"connected", "warning", "error" eller "unconfigured" (styrer farven i statusfeltet).</summary>
    public string State { get; set; } = string.Empty;

    /// <summary>Teksten i statusfeltet, fx "Klar".</summary>
    public string Text { get; set; } = string.Empty;

    /// <summary>Anden linje, fx "Forbundet til server · Ollama".</summary>
    public string? Detail { get; set; }

    /// <summary>Assistentens navn fra Indstillinger (sidebaren). null, når api ikke svarer.</summary>
    public string? AssistantName { get; set; }

    /// <summary>Adressen til assistentens billede, eller null for standardikonet.</summary>
    public string? AvatarUrl { get; set; }

    /// <summary>Brugerens tema: System, Light eller Dark. null, når api ikke svarer.</summary>
    public string? Theme { get; set; }
}
