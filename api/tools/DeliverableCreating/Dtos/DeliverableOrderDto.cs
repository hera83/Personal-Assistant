namespace api.Tools.DeliverableCreating.Dtos;

/// <summary>Den bestilte leverance: hvor filen bliver gemt, og at den laves i baggrunden.</summary>
public class DeliverableOrderDto
{
    public Guid DeliverableId { get; set; }
    public string Kind { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}
