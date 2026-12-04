namespace api.Managers.Workspace.Dtos;

/// <summary>Udfaldet af en handling i arbejdsmappen. Forventede udfald kastes ikke (managers.md regel 5).</summary>
public enum WorkspaceOutcome
{
    Success,
    NotFound,
    InvalidName,
    InvalidContent,
    TooLarge,
    TooManyFiles,
    StorageFull
}
