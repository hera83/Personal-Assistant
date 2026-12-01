using api.Repositories.Projects.Dtos;

namespace api.Managers.Projects.Dtos;

/// <summary>Et projekt med stien til mappen og antallet af samtaler, møder og åbne opgaver (listen og Overblik).</summary>
public class ProjectSummaryDto
{
    public ProjectDto Project { get; set; } = new();

    /// <summary>Mappens sti, fx "Projekter/Kundeportal", eller null, når mappen er slettet.</summary>
    public string? FolderPath { get; set; }

    public int ConversationCount { get; set; }
    public int MeetingCount { get; set; }
    public int OpenTaskCount { get; set; }
}
