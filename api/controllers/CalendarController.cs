using api.Data.Models;
using api.Dtos.Calendar;
using api.Infrastructure.Authentication;
using api.Repositories.CalendarEvents;
using api.Repositories.CalendarEvents.Dtos;
using api.Repositories.CalendarEvents.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace api.Controllers;

/// <summary>
/// Brugerens kalender (step 21): forekomsterne i en periode, aftaler med gentagelser, rettelser af hele serien, aflysning af én forekomst og
/// sletning. Tiderne er UTC, og gentagelser regnes i dansk tid. Påmindelserne før aftalerne laves af notifikationsjobbet. Bruger-ejede.
/// </summary>
[ApiController]
[Route("[controller]/[action]")]
[Authorize(Policy = AuthorizationPolicies.UserContext)]
public class CalendarController(ICalendarEventRepository calendar, TimeProvider time) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<GetOccurrencesCalendarResponseDto>>> GetOccurrences([FromQuery] GetOccurrencesCalendarRequestDto request,
        CancellationToken cancellationToken)
    {
        var from = CalendarMapper.Utc(request.From!.Value);
        var to = CalendarMapper.Utc(request.To!.Value);
        if (to <= from || (to - from).TotalDays > CalendarEventLimits.MaxRangeDays || from.Year < CalendarEventLimits.MinQueryYear ||
            to.Year > CalendarEventLimits.MaxQueryYear)
        {
            ModelState.AddModelError(nameof(request.To),
                $"To skal være efter From og højst {CalendarEventLimits.MaxRangeDays} dage efter, mellem år {CalendarEventLimits.MinQueryYear} og {CalendarEventLimits.MaxQueryYear}.");
            return ValidationProblem(ModelState);
        }

        var occurrences = await calendar.GetOccurrencesAsync(UserContext.RequireUserId(User), from, to, cancellationToken);
        return Ok(occurrences.Select(x => x.ToGetOccurrencesCalendarResponseDto()).ToList());
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<GetByIdCalendarResponseDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var calendarEvent = await calendar.GetByIdAsync(UserContext.RequireUserId(User), id, cancellationToken);
        return calendarEvent is null ? NotFound() : Ok(calendarEvent.Fill(new GetByIdCalendarResponseDto()));
    }

    [HttpPost]
    public async Task<ActionResult<CreateCalendarResponseDto>> Create(CreateCalendarRequestDto request, CancellationToken cancellationToken)
    {
        var dto = request.ToCreateCalendarEventDto();
        if (Invalid(dto))
        {
            return ValidationProblem(ModelState);
        }

        var calendarEvent = await calendar.CreateAsync(UserContext.RequireUserId(User), dto, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = calendarEvent.Id }, calendarEvent.Fill(new CreateCalendarResponseDto()));
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<UpdateCalendarResponseDto>> Update(Guid id, UpdateCalendarRequestDto request, CancellationToken cancellationToken)
    {
        var dto = request.ToUpdateCalendarEventDto();
        if (Invalid(dto))
        {
            return ValidationProblem(ModelState);
        }

        var calendarEvent = await calendar.UpdateAsync(UserContext.RequireUserId(User), id, dto, cancellationToken);
        return calendarEvent is null ? NotFound() : Ok(calendarEvent.Fill(new UpdateCalendarResponseDto()));
    }

    /// <summary>Aflyser én forekomst af en gentaget aftale.</summary>
    [HttpPost("{id:guid}")]
    public async Task<IActionResult> CancelOccurrence(Guid id, CancelOccurrenceCalendarRequestDto request, CancellationToken cancellationToken)
    {
        var result = await calendar.CancelOccurrenceAsync(UserContext.RequireUserId(User), id, request.Date!.Value, cancellationToken);
        switch (result)
        {
            case CancelOccurrenceResult.Cancelled:
                return NoContent();
            case CancelOccurrenceResult.NotFound:
                return NotFound();
            default:
                ModelState.AddModelError(nameof(request.Date), "Aftalen gentages ikke, eller den har ingen forekomst den dag.");
                return ValidationProblem(ModelState);
        }
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        await calendar.DeleteAsync(UserContext.RequireUserId(User), id, cancellationToken) ? NoContent() : NotFound();

    private bool Invalid(CalendarEventFieldsDto dto)
    {
        foreach (var (field, message) in CalendarEventRules.Validate(dto, time.LocalTimeZone))
        {
            ModelState.AddModelError(field, message);
        }

        return !ModelState.IsValid;
    }
}
