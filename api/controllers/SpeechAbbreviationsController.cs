using api.Dtos.SpeechAbbreviations;
using api.Infrastructure.Authentication;
using api.Managers.Conversations;
using api.Repositories.SpeechAbbreviations.Dtos;
using api.Repositories.SpeechAbbreviations.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace api.Controllers;

/// <summary>
/// Brugerens egne forkortelser til oplæsning (step 58) og den indbyggede liste. De egne går før de indbyggede, når dokumenter og svar læses
/// op. Bruger-ejede.
/// </summary>
[ApiController]
[Route("[controller]/[action]")]
[Authorize(Policy = AuthorizationPolicies.UserContext)]
public class SpeechAbbreviationsController(ISpeechAbbreviationRepository speechAbbreviations) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<GetAllSpeechAbbreviationsResponseDto>>> GetAll(CancellationToken cancellationToken) =>
        Ok((await speechAbbreviations.GetAllAsync(UserContext.RequireUserId(User), cancellationToken))
            .Select(x => x.Fill(new GetAllSpeechAbbreviationsResponseDto())).ToList());

    /// <summary>De indbyggede forkortelser med alle stavemåder, i listens rækkefølge.</summary>
    [HttpGet]
    public ActionResult<List<GetBuiltInSpeechAbbreviationsResponseDto>> GetBuiltIn() =>
        Ok(SpeechAbbreviations.BuiltIn.ToGetBuiltInSpeechAbbreviationsResponseDtos());

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<GetByIdSpeechAbbreviationsResponseDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var abbreviation = await speechAbbreviations.GetByIdAsync(UserContext.RequireUserId(User), id, cancellationToken);
        return abbreviation is null ? NotFound() : Ok(abbreviation.Fill(new GetByIdSpeechAbbreviationsResponseDto()));
    }

    /// <summary>409, når brugeren allerede har forkortelsen (uden forskel på store og små bogstaver).</summary>
    [HttpPost]
    public async Task<ActionResult<CreateSpeechAbbreviationsResponseDto>> Create(CreateSpeechAbbreviationsRequestDto request, CancellationToken cancellationToken)
    {
        var result = await speechAbbreviations.CreateAsync(UserContext.RequireUserId(User), request.ToSaveSpeechAbbreviationDto(), cancellationToken);
        return result.Outcome == SaveSpeechAbbreviationOutcome.Success
            ? CreatedAtAction(nameof(GetById), new { id = result.Abbreviation!.Id }, result.Abbreviation.Fill(new CreateSpeechAbbreviationsResponseDto()))
            : Exists(request.Abbreviation);
    }

    /// <summary>404, når den ikke findes, og 409, når den nye stavemåde er en anden af brugerens forkortelser.</summary>
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<UpdateSpeechAbbreviationsResponseDto>> Update(Guid id, UpdateSpeechAbbreviationsRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await speechAbbreviations.UpdateAsync(UserContext.RequireUserId(User), id, request.ToSaveSpeechAbbreviationDto(), cancellationToken);
        return result.Outcome switch
        {
            SaveSpeechAbbreviationOutcome.Success => Ok(result.Abbreviation!.Fill(new UpdateSpeechAbbreviationsResponseDto())),
            SaveSpeechAbbreviationOutcome.NotFound => NotFound(),
            _ => Exists(request.Abbreviation)
        };
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        await speechAbbreviations.DeleteAsync(UserContext.RequireUserId(User), id, cancellationToken) ? NoContent() : NotFound();

    private ObjectResult Exists(string abbreviation) =>
        Problem(statusCode: StatusCodes.Status409Conflict, detail: $"Du har allerede forkortelsen \"{abbreviation.Trim()}\". Ret den i stedet.");
}
