using api.Dtos.Reminders;
using api.Infrastructure.Authentication;
using api.Repositories.Reminders.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace api.Controllers;

/// <summary>
/// Påmindelser (step 19): de aktive efter tid og de seneste færdige, oprettelse, rettelse, udsæt og sletning. Tidspunkterne er UTC og skal være i
/// fremtiden. Jobbet laver notifikationen, når tiden kommer. Bruger-ejede.
/// </summary>
[ApiController]
[Route("[controller]/[action]")]
[Authorize(Policy = AuthorizationPolicies.UserContext)]
public class RemindersController(IReminderRepository reminders, TimeProvider time) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<GetAllRemindersResponseDto>>> GetAll(CancellationToken cancellationToken) =>
        Ok((await reminders.GetForUserAsync(UserContext.RequireUserId(User), cancellationToken)).Select(x => x.Fill(new GetAllRemindersResponseDto())).ToList());

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<GetByIdRemindersResponseDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var reminder = await reminders.GetByIdAsync(UserContext.RequireUserId(User), id, cancellationToken);
        return reminder is null ? NotFound() : Ok(reminder.Fill(new GetByIdRemindersResponseDto()));
    }

    [HttpPost]
    public async Task<ActionResult<CreateRemindersResponseDto>> Create(CreateRemindersRequestDto request, CancellationToken cancellationToken)
    {
        if (!InFuture(request.DueAt!.Value))
        {
            return InPast(nameof(request.DueAt));
        }

        var reminder = await reminders.CreateAsync(UserContext.RequireUserId(User), request.ToCreateReminderDto(), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = reminder.Id }, reminder.Fill(new CreateRemindersResponseDto()));
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<UpdateRemindersResponseDto>> Update(Guid id, UpdateRemindersRequestDto request, CancellationToken cancellationToken)
    {
        if (!InFuture(request.DueAt!.Value))
        {
            return InPast(nameof(request.DueAt));
        }

        var reminder = await reminders.UpdateAsync(UserContext.RequireUserId(User), id, request.ToUpdateReminderDto(), cancellationToken);
        return reminder is null ? NotFound() : Ok(reminder.Fill(new UpdateRemindersResponseDto()));
    }

    /// <summary>Udsæt til et nyt tidspunkt. En færdig påmindelse bliver aktiv igen.</summary>
    [HttpPost("{id:guid}")]
    public async Task<ActionResult<SnoozeRemindersResponseDto>> Snooze(Guid id, SnoozeRemindersRequestDto request, CancellationToken cancellationToken)
    {
        if (!InFuture(request.DueAt!.Value))
        {
            return InPast(nameof(request.DueAt));
        }

        var reminder = await reminders.SnoozeAsync(UserContext.RequireUserId(User), id, RemindersMapper.Utc(request.DueAt.Value), cancellationToken);
        return reminder is null ? NotFound() : Ok(reminder.Fill(new SnoozeRemindersResponseDto()));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        await reminders.DeleteAsync(UserContext.RequireUserId(User), id, cancellationToken) ? NoContent() : NotFound();

    private bool InFuture(DateTime dueAt) => RemindersMapper.Utc(dueAt) > time.GetUtcNow().UtcDateTime;

    private ActionResult InPast(string field)
    {
        ModelState.AddModelError(field, "Tidspunktet skal være i fremtiden.");
        return ValidationProblem(ModelState);
    }
}
