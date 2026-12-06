using Microsoft.AspNetCore.Mvc;
using web.Extensions;
using web.Services.AssistantApi.Dtos.Common;
using web.Services.AssistantApi.Dtos.Projects;
using web.Services.AssistantApi.Interfaces;
using web.ViewModels.Projects;

namespace web.Controllers;

/// <summary>
/// Projekterne (step 18): listen, Nyt projekt, projektsiden med fanerne Filer, Samtaler, Møder, Noter, Opgaver og Leverancer, rettelse og
/// sletning. Alt ligger i api og gælder den indloggede bruger. id er altid projektets id, og alle ændringer går tilbage til projektsiden med
/// fanen (?fane=) og beskeden (Post/Redirect/Get). Opgaverne rettes med referatets endpoints, som gælder alle opgaver.
/// </summary>
public class ProjectsController(IAssistantApiService assistantApi) : Controller
{
    public const string MessageKey = "Projects.Message";
    public const string ErrorKey = "Projects.Error";

    /// <summary>Så mange af de nyeste samtaler kan vælges under Knyt en samtale.</summary>
    private const int ConversationChoices = 50;

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) =>
        View(Value(await assistantApi.GetProjectsAsync(cancellationToken))
            .ToIndexProjectsViewModel(TempData[MessageKey] as string, TempData[ErrorKey] as string));

    [HttpGet]
    public IActionResult New() => View(new NewProjectsViewModel().Refill());

    [HttpPost]
    public async Task<IActionResult> New(NewProjectsViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model.Refill());
        }

        var result = await assistantApi.CreateProjectAsync(model.ToSaveProjectRequestDto(), cancellationToken);
        if (!result.IsSuccess)
        {
            AddErrors(result, nameof(model.Name), nameof(model.Description), nameof(model.Status), nameof(model.Tags));
            return View(model.Refill());
        }

        TempData[MessageKey] = "Projektet er oprettet.";
        return RedirectToAction(nameof(Details), new { id = Value(result).Id });
    }

    /// <summary>Projektsiden. Kun den valgte fane henter mere fra api (mappen eller valgene til Knyt).</summary>
    [HttpGet]
    public async Task<IActionResult> Details(Guid id, string? fane, CancellationToken cancellationToken)
    {
        var result = await assistantApi.GetProjectAsync(id, cancellationToken);
        if (result.Outcome == ApiOutcome.NotFound)
        {
            return NotFound();
        }

        var tab = ProjectsViewModelMapper.Tab(fane);
        var model = Value(result).ToDetailsProjectsViewModel(tab, Today, TempData[MessageKey] as string, TempData[ErrorKey] as string);
        switch (tab)
        {
            case ProjectsViewModelMapper.FilesTab when model.FolderId is { } folderId:
                // Mappen kan være slettet eller ligge i papirkurven. Så siger siden det.
                var folder = await assistantApi.GetDocumentFolderAsync(folderId, cancellationToken);
                model.WithFolder(folder.Outcome == ApiOutcome.NotFound ? null : Value(folder));
                break;
            case ProjectsViewModelMapper.ConversationsTab:
                var history = Value(await assistantApi.GetConversationsAsync(0, ConversationChoices, includeProjects: true, cancellationToken));
                model.WithConversationOptions(history.Items, Value(await assistantApi.GetProjectsAsync(cancellationToken)));
                break;
            case ProjectsViewModelMapper.MeetingsTab:
                var meetings = Value(await assistantApi.GetMeetingsAsync(cancellationToken));
                model.WithMeetingOptions(meetings, Value(await assistantApi.GetProjectsAsync(cancellationToken)));
                break;
        }

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var result = await assistantApi.GetProjectAsync(id, cancellationToken);
        return result.Outcome == ApiOutcome.NotFound ? NotFound() : View(Value(result).ToEditProjectsViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> Edit(Guid id, EditProjectsViewModel model, CancellationToken cancellationToken)
    {
        model.Id = id;
        if (ModelState.IsValid)
        {
            var result = await assistantApi.UpdateProjectAsync(id, model.ToSaveProjectRequestDto(), cancellationToken);
            if (result.Outcome == ApiOutcome.NotFound)
            {
                return NotFound();
            }

            if (result.IsSuccess)
            {
                TempData[MessageKey] = "Projektet er gemt.";
                return RedirectToAction(nameof(Details), new { id });
            }

            AddErrors(result, nameof(model.Name), nameof(model.Description), nameof(model.Status), nameof(model.Tags));
        }

        var project = await assistantApi.GetProjectAsync(id, cancellationToken);
        return project.Outcome == ApiOutcome.NotFound ? NotFound() : View(model.Refill(Value(project).FolderPath));
    }

    /// <summary>Sletter projektet og noterne og lægger mappen i papirkurven. Samtaler og møder bliver uden projekt.</summary>
    [HttpPost]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var result = await assistantApi.DeleteProjectAsync(id, cancellationToken);
        if (result.Outcome == ApiOutcome.NotFound)
        {
            return NotFound();
        }

        Value(result);
        TempData[MessageKey] = "Projektet er slettet. Mappen ligger i papirkurven under Dokumenter, og samtaler og møder findes stadig.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Ny note fra formularen på fanen Noter.</summary>
    [HttpPost]
    public async Task<IActionResult> AddNote(Guid id, [Bind(Prefix = nameof(DetailsProjectsViewModel.NewNote))] AddNoteProjectsViewModel model,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            TempData[ErrorKey] = FirstError();
            return BackTo(ProjectsViewModelMapper.NotesTab);
        }

        return Done(await assistantApi.AddProjectNoteAsync(id, model.ToProjectNoteRequestDto(), cancellationToken), "Noten er gemt.",
            ProjectsViewModelMapper.NotesTab, notFound: null);
    }

    [HttpGet]
    public async Task<IActionResult> EditNote(Guid id, Guid noteId, CancellationToken cancellationToken)
    {
        var result = await assistantApi.GetProjectAsync(id, cancellationToken);
        if (result.Outcome == ApiOutcome.NotFound)
        {
            return NotFound();
        }

        var project = Value(result);
        var note = project.Notes.FirstOrDefault(x => x.Id == noteId);
        return note is null ? NotFound() : View(note.ToEditNoteProjectsViewModel(project));
    }

    [HttpPost]
    public async Task<IActionResult> EditNote(Guid id, EditNoteProjectsViewModel model, CancellationToken cancellationToken)
    {
        model.Id = id;
        if (ModelState.IsValid)
        {
            var result = await assistantApi.UpdateProjectNoteAsync(model.NoteId, model.ToProjectNoteRequestDto(), cancellationToken);
            if (result.Outcome == ApiOutcome.NotFound)
            {
                return NotFound();
            }

            if (result.IsSuccess)
            {
                TempData[MessageKey] = "Noten er gemt.";
                return BackTo(ProjectsViewModelMapper.NotesTab);
            }

            AddErrors(result, nameof(model.Text));
        }

        var project = await assistantApi.GetProjectAsync(id, cancellationToken);
        if (project.Outcome == ApiOutcome.NotFound)
        {
            return NotFound();
        }

        model.ProjectName = Value(project).Name;
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> DeleteNote(Guid id, Guid noteId, CancellationToken cancellationToken) =>
        Done(await assistantApi.DeleteProjectNoteAsync(noteId, cancellationToken), "Noten er slettet.", ProjectsViewModelMapper.NotesTab,
            "Noten findes ikke længere.");

    /// <summary>Ny opgave fra formularen på fanen Opgaver.</summary>
    [HttpPost]
    public async Task<IActionResult> AddTask(Guid id, [Bind(Prefix = nameof(DetailsProjectsViewModel.NewTask))] AddTaskProjectsViewModel model,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            TempData[ErrorKey] = FirstError();
            return BackTo(ProjectsViewModelMapper.TasksTab);
        }

        return Done(await assistantApi.AddProjectTaskAsync(id, model.ToAddProjectTaskRequestDto(), cancellationToken), "Opgaven er tilføjet.",
            ProjectsViewModelMapper.TasksTab, notFound: null);
    }

    [HttpGet]
    public async Task<IActionResult> EditTask(Guid id, Guid taskId, CancellationToken cancellationToken)
    {
        var result = await assistantApi.GetProjectAsync(id, cancellationToken);
        if (result.Outcome == ApiOutcome.NotFound)
        {
            return NotFound();
        }

        var project = Value(result);
        var task = project.Tasks.FirstOrDefault(x => x.Id == taskId);
        return task is null ? NotFound() : View(task.ToEditTaskProjectsViewModel(project));
    }

    [HttpPost]
    public async Task<IActionResult> EditTask(Guid id, EditTaskProjectsViewModel model, CancellationToken cancellationToken)
    {
        model.Id = id;
        if (ModelState.IsValid)
        {
            var result = await assistantApi.UpdateMeetingReportTaskAsync(model.TaskId, model.ToReportTaskRequestDto(), cancellationToken);
            if (result.Outcome == ApiOutcome.NotFound)
            {
                return NotFound();
            }

            if (result.IsSuccess)
            {
                TempData[MessageKey] = "Opgaven er rettet.";
                return BackTo(ProjectsViewModelMapper.TasksTab);
            }

            if (result.Outcome == ApiOutcome.Conflict)
            {
                ModelState.AddModelError(string.Empty, result.Message ?? "Opgaven kan ikke rettes lige nu.");
            }
            else
            {
                AddErrors(result, nameof(model.Title), nameof(model.Assignee), nameof(model.DueDate));
            }
        }

        var project = await assistantApi.GetProjectAsync(id, cancellationToken);
        if (project.Outcome == ApiOutcome.NotFound)
        {
            return NotFound();
        }

        model.ProjectName = Value(project).Name;
        return View(model);
    }

    /// <summary>Afkrydsning af en opgave (en knap pr. opgave).</summary>
    [HttpPost]
    public async Task<IActionResult> SetTaskDone(Guid id, Guid taskId, bool done, CancellationToken cancellationToken) =>
        Done(await assistantApi.SetMeetingReportTaskDoneAsync(taskId, ProjectsViewModelMapper.ToSetReportTaskDoneRequestDto(done), cancellationToken),
            null, ProjectsViewModelMapper.TasksTab, "Opgaven findes ikke længere.");

    [HttpPost]
    public async Task<IActionResult> DeleteTask(Guid id, Guid taskId, CancellationToken cancellationToken) =>
        Done(await assistantApi.DeleteMeetingReportTaskAsync(taskId, cancellationToken), "Opgaven er slettet.", ProjectsViewModelMapper.TasksTab,
            "Opgaven findes ikke længere.");

    /// <summary>Knyt en samtale til projektet. Hørte den til et andet projekt, flyttes den.</summary>
    [HttpPost]
    public async Task<IActionResult> LinkConversation(Guid id,
        [Bind(Prefix = nameof(DetailsProjectsViewModel.LinkConversation))] LinkConversationProjectsViewModel model, CancellationToken cancellationToken)
    {
        if (model.ConversationId is null)
        {
            TempData[ErrorKey] = "Vælg en samtale.";
            return BackTo(ProjectsViewModelMapper.ConversationsTab);
        }

        return Done(await assistantApi.LinkToProjectAsync(ProjectsViewModelMapper.ToLinkProjectRequestDto(id, model.ConversationId, null), cancellationToken),
            "Samtalen er knyttet til projektet.", ProjectsViewModelMapper.ConversationsTab, "Samtalen findes ikke længere.");
    }

    /// <summary>Fjern en samtale fra projektet. Den findes stadig under Samtaler.</summary>
    [HttpPost]
    public async Task<IActionResult> UnlinkConversation(Guid id, Guid conversationId, CancellationToken cancellationToken) =>
        Done(await assistantApi.LinkToProjectAsync(ProjectsViewModelMapper.ToLinkProjectRequestDto(null, conversationId, null), cancellationToken),
            "Samtalen er fjernet fra projektet. Den findes stadig under Samtaler.", ProjectsViewModelMapper.ConversationsTab, "Samtalen findes ikke længere.");

    /// <summary>Knyt et møde til projektet. Hørte det til et andet projekt, flyttes det.</summary>
    [HttpPost]
    public async Task<IActionResult> LinkMeeting(Guid id,
        [Bind(Prefix = nameof(DetailsProjectsViewModel.LinkMeeting))] LinkMeetingProjectsViewModel model, CancellationToken cancellationToken)
    {
        if (model.MeetingId is null)
        {
            TempData[ErrorKey] = "Vælg et møde.";
            return BackTo(ProjectsViewModelMapper.MeetingsTab);
        }

        return Done(await assistantApi.LinkToProjectAsync(ProjectsViewModelMapper.ToLinkProjectRequestDto(id, null, model.MeetingId), cancellationToken),
            "Mødet er knyttet til projektet.", ProjectsViewModelMapper.MeetingsTab, "Mødet findes ikke længere.");
    }

    /// <summary>Fjern et møde fra projektet. Det findes stadig under Møder.</summary>
    [HttpPost]
    public async Task<IActionResult> UnlinkMeeting(Guid id, Guid meetingId, CancellationToken cancellationToken) =>
        Done(await assistantApi.LinkToProjectAsync(ProjectsViewModelMapper.ToLinkProjectRequestDto(null, null, meetingId), cancellationToken),
            "Mødet er fjernet fra projektet. Det findes stadig under Møder.", ProjectsViewModelMapper.MeetingsTab, "Mødet findes ikke længere.");

    private static DateOnly Today => DateOnly.FromDateTime(DateTime.Now);

    private RedirectToActionResult BackTo(string tab) =>
        RedirectToAction(nameof(Details), new { id = RouteData.Values["id"], fane = tab == ProjectsViewModelMapper.FilesTab ? null : tab });

    /// <summary>
    /// En handling uden egen side: tilbage til projektsiden med beskeden. 400 og 409 fra api står som fejl på siden. 404 er en fejl på siden
    /// (notFound), eller "findes ikke", når det er projektet selv, der mangler (notFound null).
    /// </summary>
    private IActionResult Done(ApiResult result, string? message, string tab, string? notFound)
    {
        switch (result.Outcome)
        {
            case ApiOutcome.NotFound when notFound is null:
                return NotFound();
            case ApiOutcome.NotFound:
                TempData[ErrorKey] = notFound;
                break;
            case ApiOutcome.BadRequest or ApiOutcome.Conflict:
                TempData[ErrorKey] = result.Errors.Values.SelectMany(x => x).FirstOrDefault() ?? result.Message ?? "Det kan ikke lade sig gøre lige nu.";
                break;
            default:
                Value(result);
                if (message is not null)
                {
                    TempData[MessageKey] = message;
                }

                break;
        }

        return BackTo(tab);
    }

    private string FirstError() =>
        ModelState.Values.SelectMany(x => x.Errors).Select(x => x.ErrorMessage).FirstOrDefault() ?? "Udfyld feltet.";

    /// <summary>Valideringsfejl fra api vises i formularen. Andre fejl er uventede.</summary>
    private void AddErrors(ApiResult result, params string[] fields)
    {
        if (result.Outcome != ApiOutcome.BadRequest)
        {
            Value(result);
        }

        ModelState.AddErrors(result.Errors, fields);
    }

    private static T Value<T>(ApiResult<T> result) =>
        result.IsSuccess && result.Value is not null ? result.Value : throw new InvalidOperationException($"Uventet svar fra api: {result.Outcome}. {result.Message}");

    private static void Value(ApiResult result)
    {
        if (!result.IsSuccess)
        {
            throw new InvalidOperationException($"Uventet svar fra api: {result.Outcome}. {result.Message}");
        }
    }
}
