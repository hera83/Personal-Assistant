namespace web.Services.AssistantApi.Dtos.Deliverables;

public class CreatedDeliverableDto : DeliverableDto
{
    /// <summary>Hvor filen bliver gemt.</summary>
    public string Path { get; set; } = string.Empty;
}
