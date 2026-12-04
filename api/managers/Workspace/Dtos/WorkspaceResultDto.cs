namespace api.Managers.Workspace.Dtos;

/// <summary>Resultatet af en handling: Value ved Success, ellers Error med en dansk forklaring, som modellen kan forstå og rette sig efter.</summary>
public class WorkspaceResultDto<T>
{
    public WorkspaceOutcome Outcome { get; set; }
    public T? Value { get; set; }
    public string? Error { get; set; }

    public bool IsSuccess => Outcome == WorkspaceOutcome.Success;

    public static WorkspaceResultDto<T> Success(T value) => new() { Outcome = WorkspaceOutcome.Success, Value = value };

    public static WorkspaceResultDto<T> Fail(WorkspaceOutcome outcome, string error) => new() { Outcome = outcome, Error = error };
}
