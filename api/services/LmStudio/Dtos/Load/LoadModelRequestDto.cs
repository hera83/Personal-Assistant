namespace api.Services.LmStudio.Dtos.Load;

/// <summary>POST /api/v1/models/load. Serveren afviser ukendte felter, så kun model og context_length sendes.</summary>
public class LoadModelRequestDto
{
    public string Model { get; set; } = string.Empty;

    /// <summary>null: LM Studio's standard for modellen.</summary>
    public int? ContextLength { get; set; }
}
