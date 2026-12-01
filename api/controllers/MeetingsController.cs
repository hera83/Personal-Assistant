using api.Dtos.Meetings;
using api.Infrastructure.Authentication;
using api.Infrastructure.Logging;
using api.Managers.Meetings.Dtos;
using api.Managers.Meetings.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace api.Controllers;

/// <summary>
/// Møderne (step 15): oprettelse med samtykke, listen, et møde med transskription, noter og markeringer, lyden til afspilning (med Range,
/// så afspilleren kan springe til et tidspunkt), oversigten over mødelyd og sletning. Optagelsen kører på realtidskanalen (meeting_*).
/// Sletning af lyd og møder står i adgangsloggen.
/// </summary>
[ApiController]
[Route("[controller]/[action]")]
[Authorize(Policy = AuthorizationPolicies.UserContext)]
public class MeetingsController(IMeetingManager meetingManager, ILogger<MeetingsController> logger) : ControllerBase
{
    /// <summary>Opretter mødet og dets mappe under Møder. 400 uden samtykke (consentConfirmed) eller titel.</summary>
    [HttpPost]
    public async Task<ActionResult<CreateMeetingsResponseDto>> Create(CreateMeetingsRequestDto request, CancellationToken cancellationToken)
    {
        var userId = UserContext.RequireUserId(User);
        var result = await meetingManager.CreateAsync(userId, request.ToNewMeetingDto(), cancellationToken);
        if (result.Outcome != MeetingOutcome.Success)
        {
            return Rejected(result);
        }

        var details = (await meetingManager.GetAsync(userId, result.Meeting!.Id, cancellationToken))!;
        return CreatedAtAction(nameof(GetById), new { id = details.Meeting.Id }, details.Fill(new CreateMeetingsResponseDto()));
    }

    /// <summary>Brugerens møder, nyeste først, med lydens størrelse.</summary>
    [HttpGet]
    public async Task<ActionResult<List<GetAllMeetingsResponseDto>>> GetAll(CancellationToken cancellationToken) =>
        Ok((await meetingManager.GetAllAsync(UserContext.RequireUserId(User), cancellationToken)).Select(x => x.Fill(new GetAllMeetingsResponseDto())).ToList());

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<GetByIdMeetingsResponseDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var details = await meetingManager.GetAsync(UserContext.RequireUserId(User), id, cancellationToken);
        return details is null ? NotFound() : Ok(details.Fill(new GetByIdMeetingsResponseDto()));
    }

    /// <summary>Retter titel og deltagere.</summary>
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<UpdateMeetingsResponseDto>> Update(Guid id, UpdateMeetingsRequestDto request, CancellationToken cancellationToken)
    {
        var userId = UserContext.RequireUserId(User);
        var result = await meetingManager.UpdateAsync(userId, id, request.ToNewMeetingDto(), cancellationToken);
        if (result.Outcome != MeetingOutcome.Success)
        {
            return Rejected(result);
        }

        return Ok((await meetingManager.GetAsync(userId, id, cancellationToken))!.Fill(new UpdateMeetingsResponseDto()));
    }

    /// <summary>En note. Uden atMs under en optagelse bruges tidspunktet i optagelsen nu.</summary>
    [HttpPost("{id:guid}")]
    public async Task<ActionResult<AddNoteMeetingsResponseDto>> AddNote(Guid id, AddNoteMeetingsRequestDto request, CancellationToken cancellationToken)
    {
        var note = await meetingManager.AddNoteAsync(UserContext.RequireUserId(User), id, request.Text, request.AtMs, cancellationToken);
        return note is null ? NotFound() : Ok(note.Fill(new AddNoteMeetingsResponseDto()));
    }

    [HttpDelete("{id:guid}/{noteId:guid}")]
    public async Task<IActionResult> DeleteNote(Guid id, Guid noteId, CancellationToken cancellationToken) =>
        await meetingManager.DeleteNoteAsync(UserContext.RequireUserId(User), id, noteId, cancellationToken) ? NoContent() : NotFound();

    /// <summary>En markering (Decision eller Task). Uden atMs under en optagelse bruges tidspunktet i optagelsen nu.</summary>
    [HttpPost("{id:guid}")]
    public async Task<ActionResult<AddMarkerMeetingsResponseDto>> AddMarker(Guid id, AddMarkerMeetingsRequestDto request, CancellationToken cancellationToken)
    {
        var marker = await meetingManager.AddMarkerAsync(UserContext.RequireUserId(User), id, request.ToMarkerKind(), request.AtMs, request.Text, cancellationToken);
        return marker is null ? NotFound() : Ok(marker.Fill(new AddMarkerMeetingsResponseDto()));
    }

    [HttpDelete("{id:guid}/{markerId:guid}")]
    public async Task<IActionResult> DeleteMarker(Guid id, Guid markerId, CancellationToken cancellationToken) =>
        await meetingManager.DeleteMarkerAsync(UserContext.RequireUserId(User), id, markerId, cancellationToken) ? NoContent() : NotFound();

    /// <summary>Lyden i Ogg/Opus med Range (afspilleren springer til et tidspunkt). 404 uden lyd, eller når den er i papirkurven.</summary>
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetAudio(Guid id, CancellationToken cancellationToken)
    {
        var audio = await meetingManager.GetAudioAsync(UserContext.RequireUserId(User), id, cancellationToken);
        return audio is null ? NotFound() : PhysicalFile(audio.AbsolutePath, audio.ContentType, enableRangeProcessing: true);
    }

    /// <summary>Oversigten over mødelyd med størrelser, så lyden let kan ryddes op.</summary>
    [HttpGet]
    public async Task<ActionResult<GetAudioOverviewMeetingsResponseDto>> GetAudioOverview(CancellationToken cancellationToken) =>
        Ok((await meetingManager.GetAudioOverviewAsync(UserContext.RequireUserId(User), cancellationToken)).ToGetAudioOverviewMeetingsResponseDto());

    /// <summary>Lyden til papirkurven. Mødet og transskriptionen bliver. 409, mens der optages.</summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteAudio(Guid id, CancellationToken cancellationToken)
    {
        var outcome = await meetingManager.DeleteAudioAsync(UserContext.RequireUserId(User), id, cancellationToken);
        if (outcome == MeetingOutcome.Success)
        {
            logger.LogAudit("DeleteMeetingAudio", $"Meeting:{id}", UserContext.Describe(User));
            return NoContent();
        }

        return outcome == MeetingOutcome.Recording ? Problem(detail: "Mødet optager. Stop optagelsen først.", statusCode: StatusCodes.Status409Conflict) : NotFound();
    }

    /// <summary>Sletter mødet og lægger mappen med lyd og transskription i papirkurven. 409, mens der optages.</summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var outcome = await meetingManager.DeleteAsync(UserContext.RequireUserId(User), id, cancellationToken);
        if (outcome == MeetingOutcome.Success)
        {
            logger.LogAudit("DeleteMeeting", $"Meeting:{id}", UserContext.Describe(User));
            return NoContent();
        }

        return outcome == MeetingOutcome.Recording ? Problem(detail: "Mødet optager. Stop optagelsen først.", statusCode: StatusCodes.Status409Conflict) : NotFound();
    }

    private ActionResult Rejected(SaveMeetingResultDto result)
    {
        if (result.Outcome == MeetingOutcome.NotFound)
        {
            return NotFound();
        }

        ModelState.AddModelError(result.Field ?? string.Empty, result.Error ?? "Ugyldig forespørgsel.");
        return ValidationProblem(ModelState);
    }
}
