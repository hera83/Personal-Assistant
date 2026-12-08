using api.Data.Models;

namespace api.Repositories.People.Dtos;

/// <summary>En oplysning om en person eller en teknisk note (Kind, step 78).</summary>
public class PersonFactDto
{
    public Guid Id { get; set; }
    public Guid PersonId { get; set; }
    public string Text { get; set; } = string.Empty;
    public PersonFactSource Source { get; set; }
    public PersonFactKind Kind { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
