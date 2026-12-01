namespace web.Services.AssistantApi.Dtos.ModelRoles;

/// <summary>Resultatet af Test modeller for én rolle (POST ModelRoles/Test).</summary>
public class RoleTestResultDto
{
    public string Role { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string ModelName { get; set; } = string.Empty;
    public bool Ok { get; set; }
    public string? Error { get; set; }
    public double Seconds { get; set; }
    public double? LoadSeconds { get; set; }
    public double? TokensPerSecond { get; set; }
    public int? ContextLength { get; set; }
    public long? MeasuredVramBytes { get; set; }
    public bool? FullyInVram { get; set; }
    public long? EstimatedVramBytes { get; set; }

    /// <summary>Rollen Samtale: kaldte modellen testværktøjet? null, når modellen eller serveren ikke kan bruge værktøjer.</summary>
    public bool? ToolsOk { get; set; }

    public string? ToolsError { get; set; }

    /// <summary>Rollen Tale ind: det, modellen hørte i testsætningen fra Tale ud.</summary>
    public string? Transcript { get; set; }
}
