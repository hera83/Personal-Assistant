namespace api.Repositories.ReadAloudProfiles.Dtos;

/// <summary>Oplæsningsprofilen for et dokument (step 60). Data er JSON efter skabelonen ReadAloudProfileData.</summary>
public class ReadAloudProfileDto
{
    public Guid Id { get; set; }
    public Guid DocumentFileId { get; set; }
    public string ContentHash { get; set; } = string.Empty;
    public string Data { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
