namespace web.Services.AssistantApi.Dtos.People;

/// <summary>People/AddRelation/{id}: den anden person er Type for personen.</summary>
public class AddPersonRelationRequestDto
{
    public Guid? OtherPersonId { get; set; }
    public string Type { get; set; } = string.Empty;
    public string? Label { get; set; }
}
