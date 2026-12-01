using api.Dtos.Memory;
using api.Infrastructure.Authentication;
using api.Infrastructure.Logging;
using api.Managers.Memories.Dtos;
using api.Managers.Memories.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace api.Controllers;

/// <summary>
/// Siden Hukommelse (step 13): det, assistenten husker om brugeren, og forslagene fra samtalerne. Alt gælder den bruger, kaldet sker på
/// vegne af. Ændringer og sletninger står i adgangsloggen uden tekst.
/// </summary>
[ApiController]
[Route("[controller]/[action]")]
[Authorize(Policy = AuthorizationPolicies.UserContext)]
public class MemoryController(IMemoryManager memoryManager, ILogger<MemoryController> logger) : ControllerBase
{
    /// <summary>Alle hukommelser og forslag, senest rettet først, og om Læring og hukommelse er slået til.</summary>
    [HttpGet]
    public async Task<ActionResult<GetAllMemoryResponseDto>> GetAll(CancellationToken cancellationToken) =>
        Ok((await memoryManager.GetOverviewAsync(UserContext.RequireUserId(User), cancellationToken)).ToGetAllMemoryResponseDto());

    /// <summary>Tilføj hukommelse. 409, når det samme allerede huskes. Er det samme foreslået, godkendes forslaget.</summary>
    [HttpPost]
    public async Task<ActionResult<CreateMemoryResponseDto>> Create(CreateMemoryRequestDto request, CancellationToken cancellationToken)
    {
        var result = await memoryManager.CreateAsync(UserContext.RequireUserId(User), request.ToSaveMemoryDto(), cancellationToken);
        if (result.Outcome != SaveMemoryOutcome.Success)
        {
            return Rejected(result.Outcome);
        }

        logger.LogAudit("CreateMemory", $"MemoryItem:{result.Item!.Id}", UserContext.Describe(User));
        return Ok(result.Item.ToCreateMemoryResponseDto());
    }

    /// <summary>Retter tekst og kategori. 404, når den ikke findes, og 409, når en anden har samme tekst.</summary>
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<UpdateMemoryResponseDto>> Update(Guid id, UpdateMemoryRequestDto request, CancellationToken cancellationToken)
    {
        var result = await memoryManager.UpdateAsync(UserContext.RequireUserId(User), id, request.ToSaveMemoryDto(), cancellationToken);
        if (result.Outcome != SaveMemoryOutcome.Success)
        {
            return Rejected(result.Outcome);
        }

        logger.LogAudit("UpdateMemory", $"MemoryItem:{id}", UserContext.Describe(User));
        return Ok(result.Item!.ToUpdateMemoryResponseDto());
    }

    /// <summary>Godkender et forslag, så assistenten bruger det.</summary>
    [HttpPost("{id:guid}")]
    public async Task<ActionResult<ApproveMemoryResponseDto>> Approve(Guid id, CancellationToken cancellationToken)
    {
        var item = await memoryManager.ApproveAsync(UserContext.RequireUserId(User), id, cancellationToken);
        if (item is null)
        {
            return NotFound();
        }

        logger.LogAudit("ApproveMemory", $"MemoryItem:{id}", UserContext.Describe(User));
        return Ok(item.ToApproveMemoryResponseDto());
    }

    /// <summary>Sletter en hukommelse eller afviser et forslag.</summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        if (!await memoryManager.DeleteAsync(UserContext.RequireUserId(User), id, cancellationToken))
        {
            return NotFound();
        }

        logger.LogAudit("DeleteMemory", $"MemoryItem:{id}", UserContext.Describe(User));
        return NoContent();
    }

    /// <summary>Sletter al hukommelse og alle forslag (Indstillinger → Privatliv og data).</summary>
    [HttpDelete]
    public async Task<ActionResult<DeleteAllMemoryResponseDto>> DeleteAll(CancellationToken cancellationToken)
    {
        var userId = UserContext.RequireUserId(User);
        var deleted = await memoryManager.DeleteAllAsync(userId, cancellationToken);
        logger.LogAudit("DeleteAllMemory", $"User:{userId}", UserContext.Describe(User));
        return Ok(MemoryMapper.ToDeleteAllMemoryResponseDto(deleted));
    }

    private ActionResult Rejected(SaveMemoryOutcome outcome)
    {
        switch (outcome)
        {
            case SaveMemoryOutcome.NotFound:
                return NotFound();
            case SaveMemoryOutcome.Duplicate:
                return Problem(detail: "Det huskes allerede.", statusCode: StatusCodes.Status409Conflict);
            default:
                ModelState.AddModelError("Text", outcome == SaveMemoryOutcome.Empty ? "Skriv, hvad assistenten skal huske." : "Teksten må højst være 500 tegn.");
                return ValidationProblem(ModelState);
        }
    }
}
