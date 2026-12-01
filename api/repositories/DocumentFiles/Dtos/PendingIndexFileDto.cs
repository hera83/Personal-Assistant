namespace api.Repositories.DocumentFiles.Dtos;

/// <summary>En fil, der venter på at blive delt op i afsnit (baggrundsjobbet for alle brugere).</summary>
public class PendingIndexFileDto
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public int Version { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
}
