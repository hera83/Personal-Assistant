namespace api.Dtos.Deliverables;

public class CreateDeliverablesResponseDto : DeliverableItemDto
{
    /// <summary>Hvor filen bliver gemt, fx "Dokumenthotel/Projekter/Kundeportal/POC-specifikation – Projektmøde.md".</summary>
    public string Path { get; set; } = string.Empty;
}
