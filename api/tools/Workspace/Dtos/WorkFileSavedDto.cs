namespace api.Tools.Workspace.Dtos;

/// <summary>Resultatet af en gemning i arbejdsmappen: navnet, størrelsen og en besked, der siger, at brugeren ikke kan se filen.</summary>
public class WorkFileSavedDto
{
    public string Name { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public string Message { get; set; } = string.Empty;
}
