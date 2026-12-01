using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;
using web.Extensions;
using web.Services.AssistantApi.Dtos.Common;
using web.Services.AssistantApi.Dtos.Meetings;
using web.Services.AssistantApi.Dtos.Projects;
using web.Services.AssistantApi.Interfaces;
using web.ViewModels.Meetings;

namespace web.Controllers;

/// <summary>
/// Møderne (step 15): listen, Nyt møde med information og samtykke, optagelsen (js/meeting.js på realtidskanalen), mødet bagefter med
/// afspilleren og transskriptionen, noter og markeringer, oversigten over mødelyd og sletning. Alt ligger i api og gælder den indloggede
/// bruger. Ændringer sker kun med POST (Post/Redirect/Get), og optagelsens noter og markeringer kommer som JSON fra js/meeting.js. Det gør
/// Bekræft, Ret og Afvis af forslagene under mødet også (step 17). Her er id forslagets id, ellers er id altid mødets id.
/// </summary>
public class MeetingsController(IAssistantApiService assistantApi) : Controller
{
    public const string MessageKey = "Meetings.Message";
    public const string ErrorKey = "Meetings.Error";

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var meetings = Value(await assistantApi.GetMeetingsAsync(cancellationToken));
        var audio = Value(await assistantApi.GetMeetingAudioOverviewAsync(cancellationToken));
        var projectNames = meetings.Any(x => x.ProjectId is not null)
            ? (await ProjectsAsync(cancellationToken)).ToDictionary(x => x.Id, x => x.Name)
            : [];
        return View(meetings.ToIndexMeetingsViewModel(audio.TotalBytes, projectNames, TempData[MessageKey] as string, TempData[ErrorKey] as string));
    }

    /// <summary>Nyt møde. Fra projektsiden er projektet valgt på forhånd (projectId), og fra en aftale i kalenderen titlen (title, step 21).</summary>
    [HttpGet]
    public async Task<IActionResult> New(Guid? projectId, string? title, CancellationToken cancellationToken)
    {
        var projects = await ProjectsAsync(cancellationToken);
        var model = new NewMeetingsViewModel
        {
            AssistantName = await AssistantNameAsync(cancellationToken),
            ProjectId = projects.Any(x => x.Id == projectId) ? projectId : null,
            Title = title?.Trim() is { Length: > 0 and <= 200 } trimmed ? trimmed : string.Empty
        };
        return View(model.Refill(projects));
    }

    [HttpPost]
    public async Task<IActionResult> New(NewMeetingsViewModel model, CancellationToken cancellationToken)
    {
        var (participants, participantsError) = MeetingsViewModelMapper.ParseParticipants(model.Participants);
        if (participantsError is not null)
        {
            ModelState.AddModelError(nameof(model.Participants), participantsError);
        }

        if (!ModelState.IsValid)
        {
            model.AssistantName = await AssistantNameAsync(cancellationToken);
            return View(model.Refill(await ProjectsAsync(cancellationToken)));
        }

        var result = await assistantApi.CreateMeetingAsync(model.ToCreateMeetingRequestDto(participants), cancellationToken);
        if (!result.IsSuccess)
        {
            AddErrors(result, nameof(model.Title), nameof(model.Participants), nameof(model.ConsentConfirmed), nameof(model.ProjectId));
            model.AssistantName = await AssistantNameAsync(cancellationToken);
            return View(model.Refill(await ProjectsAsync(cancellationToken)));
        }

        return RedirectToAction(nameof(Live), new { id = Value(result).Id });
    }

    /// <summary>Optagelsen. Et møde, der er afsluttet, vises med afspilleren i stedet.</summary>
    [HttpGet]
    public async Task<IActionResult> Live(Guid id, CancellationToken cancellationToken)
    {
        var result = await assistantApi.GetMeetingAsync(id, cancellationToken);
        if (result.Outcome == ApiOutcome.NotFound)
        {
            return NotFound();
        }

        var meeting = Value(result);
        if (meeting.Status == MeetingStatuses.Stopped)
        {
            return RedirectToAction(nameof(Details), new { id });
        }

        // Forslagene er en hjælp under mødet. Kan de ikke hentes, kan mødet stadig optages, og nye forslag kommer på realtidskanalen.
        var settings = Value(await assistantApi.GetSettingsAsync(cancellationToken));
        var suggestions = await assistantApi.GetMeetingSuggestionsAsync(id, cancellationToken);
        return View(meeting.ToLiveMeetingsViewModel(settings.AssistantName is { Length: > 0 } name ? name : "Assistenten",
            suggestions.IsSuccess ? suggestions.Value ?? [] : [], settings.LiveSuggestionMinutes));
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
    {
        var result = await assistantApi.GetMeetingAsync(id, cancellationToken);
        if (result.Outcome == ApiOutcome.NotFound)
        {
            return NotFound();
        }

        var meeting = Value(result);
        var model = meeting.ToDetailsMeetingsViewModel(await AssistantNameAsync(cancellationToken), TempData[MessageKey] as string,
            TempData[ErrorKey] as string);
        if (meeting.ProjectId is { } projectId)
        {
            model.WithProject((await ProjectsAsync(cancellationToken)).FirstOrDefault(x => x.Id == projectId));
        }

        if (meeting.Status != MeetingStatuses.Stopped)
        {
            return View(model);
        }

        // Referatet og leverancerne (step 16). Mødet vises også, hvis de ikke kan hentes.
        var report = await assistantApi.GetMeetingReportAsync(id, cancellationToken);
        var deliverables = await assistantApi.GetDeliverablesAsync(id, cancellationToken);
        var tree = await assistantApi.GetDocumentTreeAsync(cancellationToken);
        return View(model.WithReport(report.IsSuccess ? report.Value : null, deliverables.IsSuccess ? deliverables.Value ?? [] : [],
            tree.IsSuccess ? tree.Value : null));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var result = await assistantApi.GetMeetingAsync(id, cancellationToken);
        return result.Outcome == ApiOutcome.NotFound ? NotFound() : View(Value(result).ToEditMeetingsViewModel(await ProjectsAsync(cancellationToken)));
    }

    [HttpPost]
    public async Task<IActionResult> Edit(Guid id, EditMeetingsViewModel model, CancellationToken cancellationToken)
    {
        model.Id = id;
        var (participants, participantsError) = MeetingsViewModelMapper.ParseParticipants(model.Participants);
        if (participantsError is not null)
        {
            ModelState.AddModelError(nameof(model.Participants), participantsError);
        }

        if (!ModelState.IsValid)
        {
            return View(model.Refill(await ProjectsAsync(cancellationToken)));
        }

        var result = await assistantApi.UpdateMeetingAsync(id, model.ToUpdateMeetingRequestDto(participants), cancellationToken);
        if (result.Outcome == ApiOutcome.NotFound)
        {
            return NotFound();
        }

        if (!result.IsSuccess)
        {
            AddErrors(result, nameof(model.Title), nameof(model.Participants), nameof(model.ProjectId));
            return View(model.Refill(await ProjectsAsync(cancellationToken)));
        }

        TempData[MessageKey] = "Mødet er rettet.";
        return Value(result).Status == MeetingStatuses.Stopped ? RedirectToAction(nameof(Details), new { id }) : RedirectToAction(nameof(Live), new { id });
    }

    /// <summary>En note fra formularen på mødet (uden tidspunkt).</summary>
    [HttpPost]
    public async Task<IActionResult> AddNote(Guid id, AddNoteMeetingsViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            TempData[ErrorKey] = ModelState.Values.SelectMany(x => x.Errors).First().ErrorMessage;
            return RedirectToAction(nameof(Details), new { id });
        }

        var result = await assistantApi.AddMeetingNoteAsync(id, model.ToAddMeetingNoteRequestDto(), cancellationToken);
        if (result.Outcome == ApiOutcome.NotFound)
        {
            return NotFound();
        }

        Value(result);
        TempData[MessageKey] = "Noten er gemt.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> DeleteNote(Guid id, Guid noteId, CancellationToken cancellationToken)
    {
        Report(await assistantApi.DeleteMeetingNoteAsync(id, noteId, cancellationToken), "Noten er slettet.", "Noten findes ikke længere.");
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> DeleteMarker(Guid id, Guid markerId, CancellationToken cancellationToken)
    {
        Report(await assistantApi.DeleteMeetingMarkerAsync(id, markerId, cancellationToken), "Markeringen er slettet.", "Markeringen findes ikke længere.");
        return RedirectToAction(nameof(Details), new { id });
    }

    /// <summary>En note under optagelsen (JSON fra js/meeting.js) på tidspunktet i optagelsen, som browseren kender det.</summary>
    [HttpPost]
    public async Task<IActionResult> Note(Guid id, [FromBody] AddNoteMeetingsViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest();
        }

        var result = await assistantApi.AddMeetingNoteAsync(id, model.ToAddMeetingNoteRequestDto(), cancellationToken);
        return result.Outcome == ApiOutcome.NotFound ? NotFound() : Json(Value(result).ToMeetingNoteViewModel());
    }

    /// <summary>En markering under optagelsen (JSON fra js/meeting.js): beslutning eller opgave på tidspunktet i optagelsen.</summary>
    [HttpPost]
    public async Task<IActionResult> Mark(Guid id, [FromBody] AddMarkerMeetingsViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest();
        }

        var result = await assistantApi.AddMeetingMarkerAsync(id, model.ToAddMeetingMarkerRequestDto(), cancellationToken);
        return result.Outcome == ApiOutcome.NotFound ? NotFound() : Json(Value(result).ToMeetingMarkerViewModel());
    }

    /// <summary>
    /// Bekræft eller Ret et forslag under optagelsen (JSON fra js/meeting.js, step 17). id er forslagets id. Svarer med forslaget, som det er
    /// nu, eller fejlen: 400 for en tekst, der ikke kan bruges, 404 for et forslag, der ikke findes, og 409, når mødet er stoppet.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> ConfirmSuggestion(Guid id, [FromBody] ConfirmSuggestionMeetingsViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return SuggestionError(StatusCodes.Status400BadRequest,
                ModelState.Values.SelectMany(x => x.Errors).Select(x => x.ErrorMessage).FirstOrDefault(x => x.Length > 0) ?? "Forslaget kunne ikke gemmes.");
        }

        var result = await assistantApi.ConfirmMeetingSuggestionAsync(id, model.ToConfirmSuggestionRequestDto(), cancellationToken);
        return result.IsSuccess
            ? Json(MeetingsViewModelMapper.ToSuggestionResultMeetingsViewModel(Value(result).ToMeetingSuggestionViewModel(), null))
            : SuggestionFailed(result);
    }

    /// <summary>Afvis et forslag under optagelsen (JSON fra js/meeting.js, step 17). id er forslagets id.</summary>
    [HttpPost]
    public async Task<IActionResult> RejectSuggestion(Guid id, CancellationToken cancellationToken)
    {
        var result = await assistantApi.RejectMeetingSuggestionAsync(id, cancellationToken);
        return result.IsSuccess ? Json(MeetingsViewModelMapper.ToSuggestionResultMeetingsViewModel(null, null)) : SuggestionFailed(result);
    }

    /// <summary>Oversigten over mødelyd med størrelser, så lyden let kan ryddes op.</summary>
    [HttpGet]
    public async Task<IActionResult> Audio(CancellationToken cancellationToken) =>
        View(Value(await assistantApi.GetMeetingAudioOverviewAsync(cancellationToken)).ToAudioMeetingsViewModel(TempData[MessageKey] as string,
            TempData[ErrorKey] as string));

    /// <summary>Lyden til papirkurven. Mødet og transskriptionen bliver. returnTo=audio sender tilbage til oversigten.</summary>
    [HttpPost]
    public async Task<IActionResult> DeleteAudio(Guid id, string? returnTo, CancellationToken cancellationToken)
    {
        var result = await assistantApi.DeleteMeetingAudioAsync(id, cancellationToken);
        if (result.Outcome == ApiOutcome.Conflict)
        {
            TempData[ErrorKey] = "Mødet optager stadig. Stop optagelsen, før lyden slettes.";
        }
        else
        {
            Report(result, "Lyden er lagt i papirkurven under Dokumenter. Mødet og transskriptionen er der stadig.", "Mødet har ingen lyd.");
        }

        return returnTo == "audio" ? RedirectToAction(nameof(Audio)) : RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var result = await assistantApi.DeleteMeetingAsync(id, cancellationToken);
        if (result.Outcome == ApiOutcome.Conflict)
        {
            TempData[ErrorKey] = "Mødet optager stadig. Stop optagelsen, før mødet slettes.";
            return RedirectToAction(nameof(Live), new { id });
        }

        Report(result, "Mødet er slettet. Mappen med lyden og transskriptionen ligger i papirkurven under Dokumenter.", "Mødet findes ikke længere.");
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Lyden til afspilleren, streamet fra api med Range, så et klik på et tidspunkt kan springe dertil.</summary>
    [HttpGet]
    public async Task<IActionResult> AudioFile(Guid id, CancellationToken cancellationToken)
    {
        var result = await assistantApi.OpenMeetingAudioAsync(id, Request.GetTypedHeaders().Range is { } range ? ToRange(range) : null, cancellationToken);
        if (result.Outcome == ApiOutcome.NotFound)
        {
            return NotFound();
        }

        var audio = Value(result);
        Response.StatusCode = audio.StatusCode;
        Response.Headers.AcceptRanges = "bytes";
        Response.Headers.XContentTypeOptions = "nosniff";
        Response.Headers.CacheControl = "private, no-cache";
        if (audio.ContentRange is not null)
        {
            Response.Headers.ContentRange = audio.ContentRange;
        }

        if (audio.StatusCode == StatusCodes.Status416RangeNotSatisfiable)
        {
            return new EmptyResult();
        }

        Response.ContentType = audio.ContentType;
        Response.ContentLength = audio.ContentLength;
        await using (audio.Content)
        {
            await audio.Content.CopyToAsync(Response.Body, cancellationToken);
        }

        return new EmptyResult();
    }

    // De forventede fejl fra api som JSON med en besked, siden kan vise. Alt andet er uventet og giver fejlsiden som de andre actions.
    private JsonResult SuggestionFailed(ApiResult result) => result.Outcome switch
    {
        ApiOutcome.NotFound => SuggestionError(StatusCodes.Status404NotFound, "Forslaget findes ikke længere."),
        ApiOutcome.BadRequest => SuggestionError(StatusCodes.Status400BadRequest,
            result.Errors.Values.SelectMany(x => x).FirstOrDefault() ?? result.Message ?? "Forslaget kunne ikke gemmes."),
        ApiOutcome.Conflict => SuggestionError(StatusCodes.Status409Conflict,
            result.Message ?? "Mødet er stoppet. Ret beslutningerne og opgaverne i referatet i stedet."),
        _ => throw new InvalidOperationException($"Uventet svar fra api: {result.Outcome}. {result.Message}")
    };

    private static JsonResult SuggestionError(int statusCode, string error) =>
        new(MeetingsViewModelMapper.ToSuggestionResultMeetingsViewModel(null, error)) { StatusCode = statusCode };

    /// <summary>Projekterne til feltet Projekt og projektets navn på listen og mødet (step 18).</summary>
    private async Task<List<ProjectDto>> ProjectsAsync(CancellationToken cancellationToken) =>
        Value(await assistantApi.GetProjectsAsync(cancellationToken));

    private async Task<string> AssistantNameAsync(CancellationToken cancellationToken) =>
        (await assistantApi.GetStatusAsync(cancellationToken)).Assistant?.AssistantName is { Length: > 0 } name ? name : "Assistenten";

    private static System.Net.Http.Headers.RangeHeaderValue ToRange(RangeHeaderValue range)
    {
        var converted = new System.Net.Http.Headers.RangeHeaderValue();
        foreach (var item in range.Ranges)
        {
            converted.Ranges.Add(new System.Net.Http.Headers.RangeItemHeaderValue(item.From, item.To));
        }

        return converted;
    }

    private void Report(ApiResult result, string message, string notFound)
    {
        if (result.Outcome == ApiOutcome.NotFound)
        {
            TempData[ErrorKey] = notFound;
            return;
        }

        Value(result);
        TempData[MessageKey] = message;
    }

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
