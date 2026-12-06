using web.ViewModels.Deliverables;

namespace web.ViewModels.Projects;

/// <summary>Projektsiden med fanerne Filer, Samtaler, Møder, Noter, Opgaver og Leverancer. Kun den valgte fane fyldes.</summary>
public class DetailsProjectsViewModel
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string StatusKind { get; set; } = string.Empty;
    public string StatusLabel { get; set; } = string.Empty;
    public List<string> Tags { get; set; } = [];

    /// <summary>filer, samtaler, moeder, noter, opgaver eller leverancer.</summary>
    public string Tab { get; set; } = ProjectsViewModelMapper.FilesTab;

    public List<ProjectTabViewModel> Tabs { get; set; } = [];

    public Guid? FolderId { get; set; }
    public string? FolderPath { get; set; }

    /// <summary>Mappen er slettet eller ligger i papirkurven. Gem projektet under Ret, så oprettes den igen.</summary>
    public bool FolderMissing { get; set; }

    /// <summary>Projektbeskrivelsen øverst på fanen Filer (step 66), eller null uden mappe.</summary>
    public ProjectBriefViewModel? Brief { get; set; }

    public List<ProjectFolderViewModel> Folders { get; set; } = [];

    /// <summary>Filerne i projektets mappe uden projektbeskrivelsen, som vises for sig.</summary>
    public List<ProjectFileViewModel> Files { get; set; } = [];
    public List<ProjectConversationViewModel> Conversations { get; set; } = [];

    /// <summary>Formularen Knyt en samtale på fanen Samtaler.</summary>
    public LinkConversationProjectsViewModel LinkConversation { get; set; } = new();

    public List<ProjectMeetingViewModel> Meetings { get; set; } = [];

    /// <summary>Formularen Knyt et møde på fanen Møder.</summary>
    public LinkMeetingProjectsViewModel LinkMeeting { get; set; } = new();

    public List<ProjectNoteViewModel> Notes { get; set; } = [];
    public List<ProjectTaskViewModel> Tasks { get; set; } = [];
    public List<DeliverableItemViewModel> Deliverables { get; set; } = [];

    /// <summary>Formularen Tilføj opgave på fanen Opgaver.</summary>
    public AddTaskProjectsViewModel NewTask { get; set; } = new();

    /// <summary>Formularen Ny note på fanen Noter.</summary>
    public AddNoteProjectsViewModel NewNote { get; set; } = new();

    public string? Message { get; set; }
    public string? Error { get; set; }
}
