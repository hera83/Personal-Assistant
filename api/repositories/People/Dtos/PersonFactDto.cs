using api.Data.Models;

namespace api.Repositories.People.Dtos;

/// <summary>En oplysning om en person.</summary>
public class PersonFactDto
{
    public Guid Id { get; set; }
    public Guid PersonId { get; set; }
    public string Text { get; set; } = string.Empty;
    public PersonFactSource Source { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
