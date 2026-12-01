namespace api.Tools.FreeTimeFinding.Dtos;

public class FreeTimeDto
{
    public int DurationMinutes { get; set; }
    public List<FreeSlotItemDto> Slots { get; set; } = [];
    public string? Note { get; set; }
}
