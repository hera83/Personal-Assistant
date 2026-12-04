namespace api.Managers.Workspace.Dtos;

/// <summary>Et stykke af en fil i arbejdsmappen: teksten fra Offset og hvor meget, der er i alt.</summary>
public class WorkspaceTextSegmentDto
{
    public string Name { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    public int Offset { get; set; }
    public int TotalChars { get; set; }
    public bool HasMore => Offset + Text.Length < TotalChars;
}
