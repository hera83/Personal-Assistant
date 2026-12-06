using System.Globalization;
using Microsoft.AspNetCore.Mvc.Rendering;
using web.Extensions;
using web.Services.AssistantApi.Dtos.Conversations;
using web.Services.AssistantApi.Dtos.Deliverables;
using web.Services.AssistantApi.Dtos.Documents;
using web.Services.AssistantApi.Dtos.MeetingReports;
using web.Services.AssistantApi.Dtos.Meetings;
using web.Services.AssistantApi.Dtos.Projects;
using web.ViewModels.Deliverables;
using web.ViewModels.Documents;
using web.ViewModels.Meetings;

namespace web.ViewModels.Projects;

/// <summary>Projekterne (step 18): listen, formularerne, projektsiden med fanerne og bestillingerne til api.</summary>
public static class ProjectsViewModelMapper
{
    public const string Active = "Active";
    public const string OnHold = "OnHold";
    public const string Completed = "Completed";

    public const string FilesTab = "filer";
    public const string ConversationsTab = "samtaler";
    public const string MeetingsTab = "moeder";
    public const string NotesTab = "noter";
    public const string TasksTab = "opgaver";
    public const string DeliverablesTab = "leverancer";

    private static readonly string[] TabKeys = [FilesTab, ConversationsTab, MeetingsTab, NotesTab, TasksTab, DeliverablesTab];
    private static readonly CultureInfo Danish = CultureInfo.GetCultureInfo("da-DK");

    /// <summary>Fanen fra adressen, ellers Filer.</summary>
    public static string Tab(string? value) => value is not null && TabKeys.Contains(value) ? value : FilesTab;

    /// <summary>Aktive projekter først, så dem på pause og til sidst de afsluttede. Inden for hver status i api's rækkefølge (navnet).</summary>
    public static IndexProjectsViewModel ToIndexProjectsViewModel(this List<ProjectDto> projects, string? message, string? error) => new()
    {
        Items = projects.OrderBy(x => StatusOrder(x.Status)).Select(ToProjectCardViewModel).ToList(),
        Message = message,
        Error = error
    };

    public static ProjectCardViewModel ToProjectCardViewModel(this ProjectDto project)
    {
        var (kind, label) = Status(project.Status);
        return new ProjectCardViewModel
        {
            Id = project.Id,
            Name = project.Name,
            Description = project.Description,
            StatusKind = kind,
            StatusLabel = label,
            Tags = project.Tags,
            CountsText = CountsText(project.ConversationCount, project.MeetingCount, project.OpenTaskCount),
            UpdatedText = project.UpdatedAt.ToLocalDisplay()
        };
    }

    /// <summary>Mærket for status: active, onhold eller completed og teksten.</summary>
    public static (string Kind, string Label) Status(string status) => status switch
    {
        OnHold => ("onhold", "På pause"),
        Completed => ("completed", "Afsluttet"),
        _ => ("active", "Aktivt")
    };

    /// <summary>Fx "2 samtaler · 1 møde · 3 åbne opgaver", eller "Intet knyttet til endnu".</summary>
    public static string CountsText(int conversations, int meetings, int openTasks)
    {
        List<string> parts = [];
        if (conversations > 0)
        {
            parts.Add(conversations == 1 ? "1 samtale" : $"{conversations} samtaler");
        }

        if (meetings > 0)
        {
            parts.Add(meetings == 1 ? "1 møde" : $"{meetings} møder");
        }

        if (openTasks > 0)
        {
            parts.Add(openTasks == 1 ? "1 åben opgave" : $"{openTasks} åbne opgaver");
        }

        return parts.Count == 0 ? "Intet knyttet til endnu" : string.Join(" · ", parts);
    }

    public static NewProjectsViewModel Refill(this NewProjectsViewModel model)
    {
        model.StatusOptions = StatusOptions(model.Status);
        return model;
    }

    public static EditProjectsViewModel Refill(this EditProjectsViewModel model, string? folderPath)
    {
        model.StatusOptions = StatusOptions(model.Status);
        model.FolderPath = folderPath;
        return model;
    }

    public static EditProjectsViewModel ToEditProjectsViewModel(this ProjectDto project) => new EditProjectsViewModel
    {
        Id = project.Id,
        Name = project.Name,
        Description = project.Description.Length == 0 ? null : project.Description,
        Status = project.Status,
        Tags = project.Tags.Count == 0 ? null : string.Join(", ", project.Tags)
    }.Refill(project.FolderPath);

    public static SaveProjectRequestDto ToSaveProjectRequestDto(this NewProjectsViewModel model) =>
        ToSaveProjectRequestDto(model.Name, model.Description, model.Status, model.Tags);

    public static SaveProjectRequestDto ToSaveProjectRequestDto(this EditProjectsViewModel model) =>
        ToSaveProjectRequestDto(model.Name, model.Description, model.Status, model.Tags);

    /// <summary>Tags skrives adskilt med komma. Tomme fjernes, og api fjerner dubletter.</summary>
    public static List<string> ParseTags(string? text) =>
        (text ?? string.Empty).Split([',', ';', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();

    public static DetailsProjectsViewModel ToDetailsProjectsViewModel(this ProjectDetailsDto project, string tab, DateOnly today, string? message,
        string? error)
    {
        var (kind, label) = Status(project.Status);
        return new DetailsProjectsViewModel
        {
            Id = project.Id,
            Name = project.Name,
            Description = project.Description,
            StatusKind = kind,
            StatusLabel = label,
            Tags = project.Tags,
            Tab = tab,
            Tabs =
            [
                NewTab(FilesTab, "Filer", "folder-open", null, tab),
                NewTab(ConversationsTab, "Samtaler", "messages-square", project.ConversationCount, tab),
                NewTab(MeetingsTab, "Møder", "users", project.MeetingCount, tab),
                NewTab(NotesTab, "Noter", "list", project.Notes.Count, tab),
                NewTab(TasksTab, "Opgaver", "square-check", project.OpenTaskCount, tab),
                NewTab(DeliverablesTab, "Leverancer", "sparkles", project.Deliverables.Count, tab)
            ],
            FolderId = project.FolderId,
            FolderPath = project.FolderPath,
            FolderMissing = project.FolderId is null,
            Brief = project.BriefFileId is { } briefId && project.FolderId is not null
                ? new ProjectBriefViewModel { FileId = briefId, Name = Path.GetFileName(project.BriefPath) ?? string.Empty, Path = project.BriefPath ?? string.Empty }
                : null,
            Conversations = project.Conversations.Select(ToProjectConversationViewModel).ToList(),
            Meetings = project.Meetings.Select(ToProjectMeetingViewModel).ToList(),
            Notes = project.Notes.Select(ToProjectNoteViewModel).ToList(),
            Tasks = project.Tasks
                .OrderBy(x => x.IsDone)
                .ThenBy(x => x.DueDate is null)
                .ThenBy(x => x.DueDate)
                .Select(x => ToProjectTaskViewModel(x, today))
                .ToList(),
            Deliverables = project.Deliverables.Select(ToDeliverableItemViewModel).ToList(),
            Message = message,
            Error = error
        };
    }

    /// <summary>Fanen Filer: mappens undermapper og filer. Uden mappe (slettet eller i papirkurven) siger siden det.</summary>
    public static DetailsProjectsViewModel WithFolder(this DetailsProjectsViewModel model, DocumentFolderDto? folder)
    {
        if (folder is null)
        {
            model.FolderMissing = true;
            return model;
        }

        model.FolderPath = folder.Path;
        model.Folders = folder.Folders.Select(x => new ProjectFolderViewModel { Id = x.Id, Name = x.Name }).ToList();
        var files = folder.Files.Select(ToProjectFileViewModel).ToList();
        if (model.Brief is { } brief && files.FirstOrDefault(x => x.Id == brief.FileId) is { } briefFile)
        {
            // Projektbeskrivelsen står for sig øverst og ikke også på listen.
            files.Remove(briefFile);
            brief.Name = briefFile.Name;
            brief.MetaText = briefFile.MetaText;
        }

        model.Files = files;
        return model;
    }

    /// <summary>Samtaler, der kan knyttes til projektet: de nyeste uden for projektet, med projektet, de hører til nu.</summary>
    public static DetailsProjectsViewModel WithConversationOptions(this DetailsProjectsViewModel model, List<ConversationHistoryItemDto> conversations,
        List<ProjectDto> projects)
    {
        var names = projects.ToDictionary(x => x.Id, x => x.Name);
        model.LinkConversation.Options = conversations
            .Where(x => x.ProjectId != model.Id)
            .Select(x => new SelectListItem(OptionText(x.Title, x.LastMessageAt, x.ProjectId, names), x.Id.ToString()))
            .ToList();
        return model;
    }

    /// <summary>Møder, der kan knyttes til projektet: alle uden for projektet, med projektet, de hører til nu.</summary>
    public static DetailsProjectsViewModel WithMeetingOptions(this DetailsProjectsViewModel model, List<MeetingListItemDto> meetings, List<ProjectDto> projects)
    {
        var names = projects.ToDictionary(x => x.Id, x => x.Name);
        model.LinkMeeting.Options = meetings
            .Where(x => x.ProjectId != model.Id)
            .Select(x => new SelectListItem(OptionText(x.Title, x.StartedAt ?? x.CreatedAt, x.ProjectId, names), x.Id.ToString()))
            .ToList();
        return model;
    }

    public static ProjectNoteRequestDto ToProjectNoteRequestDto(this AddNoteProjectsViewModel model) => new() { Text = model.Text.Trim() };

    public static ProjectNoteRequestDto ToProjectNoteRequestDto(this EditNoteProjectsViewModel model) => new() { Text = model.Text.Trim() };

    public static EditNoteProjectsViewModel ToEditNoteProjectsViewModel(this ProjectNoteDto note, ProjectDetailsDto project) => new()
    {
        Id = project.Id,
        NoteId = note.Id,
        ProjectName = project.Name,
        Text = note.Text
    };

    public static AddProjectTaskRequestDto ToAddProjectTaskRequestDto(this AddTaskProjectsViewModel model) => new()
    {
        Title = model.Title.Trim(),
        Assignee = string.IsNullOrWhiteSpace(model.Assignee) ? null : model.Assignee.Trim(),
        DueDate = model.DueDate
    };

    public static EditTaskProjectsViewModel ToEditTaskProjectsViewModel(this ProjectTaskDto task, ProjectDetailsDto project) => new()
    {
        Id = project.Id,
        TaskId = task.Id,
        ProjectName = project.Name,
        MeetingTitle = task.MeetingTitle,
        Title = task.Title,
        Assignee = task.Assignee,
        DueDate = task.DueDate,
        Origin = task.Origin
    };

    /// <summary>Opgaven rettes med referatets endpoint, som gælder alle opgaver. Oprindelsen beholdes.</summary>
    public static ReportTaskRequestDto ToReportTaskRequestDto(this EditTaskProjectsViewModel model) => new()
    {
        Title = model.Title.Trim(),
        Assignee = string.IsNullOrWhiteSpace(model.Assignee) ? null : model.Assignee.Trim(),
        DueDate = model.DueDate,
        Origin = model.Origin == "Suggested" ? "Suggested" : "Decided"
    };

    public static SetReportTaskDoneRequestDto ToSetReportTaskDoneRequestDto(bool done) => new() { Done = done };

    /// <summary>Knyt en samtale eller et møde til projektet, eller fjern det fra projektet (projectId null).</summary>
    public static LinkProjectRequestDto ToLinkProjectRequestDto(Guid? projectId, Guid? conversationId, Guid? meetingId) => new()
    {
        ProjectId = projectId,
        ConversationId = conversationId,
        MeetingId = meetingId
    };

    /// <summary>Valgene til feltet Projekt på et møde: Intet projekt og projekterne, afsluttede sidst og markeret.</summary>
    public static List<SelectListItem> ProjectOptions(List<ProjectDto> projects, Guid? selected)
    {
        List<SelectListItem> options = [new("Intet projekt", string.Empty, selected is null)];
        options.AddRange(projects
            .OrderBy(x => StatusOrder(x.Status))
            .Select(x => new SelectListItem(x.Status == Completed ? $"{x.Name} (afsluttet)" : x.Name, x.Id.ToString(), x.Id == selected)));
        return options;
    }

    /// <summary>Fx "Overskredet" eller "I dag" til fristen, ellers null.</summary>
    public static string? DueKind(DateOnly? dueDate, bool isDone, DateOnly today) =>
        isDone || dueDate is null ? null : dueDate < today ? "overdue" : dueDate == today ? "today" : null;

    public static string? DueText(DateOnly? dueDate) => dueDate?.ToString("d. MMM yyyy", Danish);

    private static ProjectTabViewModel NewTab(string key, string label, string icon, int? count, string active) => new()
    {
        Key = key,
        Label = label,
        Icon = icon,
        Count = count,
        Active = key == active
    };

    private static ProjectConversationViewModel ToProjectConversationViewModel(ProjectConversationDto conversation) => new()
    {
        Id = conversation.Id,
        Title = conversation.Title,
        Summary = conversation.Summary,
        MetaText = $"{conversation.LastMessageAt.ToLocalDisplay()} · {(conversation.MessageCount == 1 ? "1 besked" : $"{conversation.MessageCount} beskeder")}"
    };

    private static ProjectMeetingViewModel ToProjectMeetingViewModel(ProjectMeetingDto meeting)
    {
        var (kind, label) = MeetingsViewModelMapper.Status(meeting.Status);
        var (reportLabel, reportClass) = MeetingsViewModelMapper.ReportListLabel(meeting.ReportStatus, meeting.ReportReviewed);
        var when = meeting.StartedAt?.ToLocalDisplay() ?? "Oprettet " + meeting.CreatedAt.ToLocalDisplay();
        var participants = meeting.ParticipantCount switch { 0 => "ingen deltagere", 1 => "1 deltager", var n => $"{n} deltagere" };
        return new ProjectMeetingViewModel
        {
            Id = meeting.Id,
            Title = meeting.Title,
            StatusKind = kind,
            StatusLabel = label,
            IsStopped = meeting.Status == MeetingStatuses.Stopped,
            MetaText = meeting.StartedAt is null ? $"{when} · {participants}" : $"{when} · {MeetingsViewModelMapper.Duration(meeting.DurationMs)} · {participants}",
            ReportLabel = reportLabel,
            ReportClass = reportClass
        };
    }

    private static ProjectNoteViewModel ToProjectNoteViewModel(ProjectNoteDto note) => new()
    {
        Id = note.Id,
        Text = note.Text,
        WhenText = note.UpdatedAt > note.CreatedAt.AddSeconds(1)
            ? $"{note.CreatedAt.ToLocalDisplay()} · rettet {note.UpdatedAt.ToLocalDisplay()}"
            : note.CreatedAt.ToLocalDisplay()
    };

    private static ProjectTaskViewModel ToProjectTaskViewModel(ProjectTaskDto task, DateOnly today) => new()
    {
        Id = task.Id,
        Title = task.Title,
        Assignee = task.Assignee,
        Initials = task.Assignee is null ? null : MeetingsViewModelMapper.Initials(task.Assignee),
        DueText = DueText(task.DueDate),
        DueKind = DueKind(task.DueDate, task.IsDone, today),
        IsDone = task.IsDone,
        Suggested = task.Origin == "Suggested",
        MeetingId = task.MeetingId,
        MeetingTitle = task.MeetingTitle
    };

    private static ProjectFileViewModel ToProjectFileViewModel(DocumentFileItemDto file)
    {
        var kind = DocumentsViewModelMapper.KindOf(file.Name);
        return new ProjectFileViewModel
        {
            Id = file.Id,
            Name = file.Name,
            Icon = DocumentsViewModelMapper.Icon(kind),
            MetaText = $"{DocumentsViewModelMapper.KindText(kind)} · {file.SizeBytes.ToByteSizeDisplay()} · {file.ContentUpdatedAt.ToLocalDisplay()}"
        };
    }

    /// <summary>Leverancen vises som på mødets side og siden Leverancer.</summary>
    private static DeliverableItemViewModel ToDeliverableItemViewModel(ProjectDeliverableDto deliverable) =>
        DeliverablesViewModelMapper.ToDeliverableItemViewModel(new DeliverableDto
        {
            Id = deliverable.Id,
            Kind = deliverable.Kind,
            KindName = deliverable.KindName,
            Status = deliverable.Status,
            MeetingId = deliverable.MeetingId,
            MeetingTitle = deliverable.MeetingTitle,
            ConversationId = deliverable.ConversationId,
            ConversationTitle = deliverable.ConversationTitle,
            FileName = deliverable.FileName,
            FileId = deliverable.FileId,
            FileInTrash = deliverable.FileInTrash,
            FileSizeBytes = deliverable.FileSizeBytes,
            Error = deliverable.Error,
            CreatedAt = deliverable.CreatedAt
        });

    private static string OptionText(string title, DateTime when, Guid? projectId, Dictionary<Guid, string> projects) =>
        projectId is { } id && projects.TryGetValue(id, out var name)
            ? $"{title} ({when.ToLocalDisplay()}, i projektet {name})"
            : $"{title} ({when.ToLocalDisplay()})";

    private static List<SelectListItem> StatusOptions(string selected) =>
    [
        new("Aktivt", Active, selected == Active),
        new("På pause", OnHold, selected == OnHold),
        new("Afsluttet", Completed, selected == Completed)
    ];

    private static SaveProjectRequestDto ToSaveProjectRequestDto(string name, string? description, string status, string? tags) => new()
    {
        Name = name.Trim(),
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
        Status = status,
        Tags = ParseTags(tags)
    };

    private static int StatusOrder(string status) => status switch
    {
        Active => 0,
        OnHold => 1,
        _ => 2
    };
}
