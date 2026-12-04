namespace api.Tools.Workspace.Dtos;

/// <summary>Resultatet af en sletning i arbejdsmappen.</summary>
public class WorkFileDeletedDto
{
    public string Name { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}
