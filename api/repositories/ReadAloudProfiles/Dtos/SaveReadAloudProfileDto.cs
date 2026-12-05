namespace api.Repositories.ReadAloudProfiles.Dtos;

/// <summary>Profilen, der gemmes for et dokument: hashen af teksten og data som JSON.</summary>
public class SaveReadAloudProfileDto
{
    public string ContentHash { get; set; } = string.Empty;
    public string Data { get; set; } = string.Empty;
}
