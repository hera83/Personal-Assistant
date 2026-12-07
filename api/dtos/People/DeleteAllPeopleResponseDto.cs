namespace api.Dtos.People;

public class DeleteAllPeopleResponseDto
{
    /// <summary>Antal slettede personer. Deres oplysninger og relationer er slettet med dem.</summary>
    public int Deleted { get; set; }
}
