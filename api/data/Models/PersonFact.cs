namespace api.Data.Models;

/// <summary>En oplysning om en person i personregistret (step 73), fx "Spiller håndbold om tirsdagen". Slettes med personen.</summary>
public class PersonFact : EntityBase
{
    public Guid UserId { get; set; }

    public Guid PersonId { get; set; }

    public string Text { get; set; } = string.Empty;

    public PersonFactSource Source { get; set; } = PersonFactSource.User;
}
