namespace api.Repositories.McpServers.Dtos;

/// <summary>Hvad der skete, da serverens værktøjsliste blev gemt.</summary>
public class SyncMcpToolsResultDto
{
    /// <summary>Værktøjer i serverens liste nu.</summary>
    public int Total { get; set; }

    /// <summary>Nye værktøjer. De er ikke aktiveret.</summary>
    public int Added { get; set; }

    /// <summary>Værktøjer, der ikke længere er i listen.</summary>
    public int Removed { get; set; }

    /// <summary>Aktiverede værktøjer, hvor serveren har ændret beskrivelsen eller skemaet. De er slået fra.</summary>
    public int Disabled { get; set; }

    /// <summary>Serveren meldte flere værktøjer end Limit. De sidste er ikke gemt.</summary>
    public bool Truncated { get; set; }

    /// <summary>Så mange værktøjer gemmes højst pr. server.</summary>
    public int Limit { get; set; }
}
