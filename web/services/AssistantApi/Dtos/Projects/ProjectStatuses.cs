namespace web.Services.AssistantApi.Dtos.Projects;

public static class ProjectStatuses
{
    public const string Active = "Active";
    public const string OnHold = "OnHold";
    public const string Completed = "Completed";

    public static readonly string[] All = [Active, OnHold, Completed];
}
