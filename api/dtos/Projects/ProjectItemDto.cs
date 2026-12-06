namespace api.Dtos.Projects;

/// <summary>Et projekt med mappen og antallet af samtaler, møder og åbne opgaver (fælles for svarene).</summary>
public class ProjectItemDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    /// <summary>Active, OnHold eller Completed.</summary>
    public string Status { get; set; } = string.Empty;

    public List<string> Tags { get; set; } = [];
    public Guid? FolderId { get; set; }

    /// <summary>Fx "Projekter/Kundeportal", eller null, når mappen er slettet.</summary>
    public string? FolderPath { get; set; }

    /// <summary>Projektbeskrivelsen (step 66), eller null, før den er oprettet.</summary>
    public Guid? BriefFileId { get; set; }

    public int ConversationCount { get; set; }
    public int MeetingCount { get; set; }
    public int OpenTaskCount { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
