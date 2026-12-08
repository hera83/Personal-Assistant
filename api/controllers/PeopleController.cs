using api.Data.Models;
using api.Dtos.People;
using api.Infrastructure.Authentication;
using api.Infrastructure.Logging;
using api.Managers.People.Dtos;
using api.Managers.People.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace api.Controllers;

/// <summary>
/// Personregistret (step 73): personer (brugeren selv med Det er mig, familien, venner og kolleger), frie oplysninger om dem og relationerne
/// mellem dem. Alt gælder den bruger, kaldet sker på vegne af. Ændringer og sletninger står i adgangsloggen med id'er, aldrig navne eller tekst.
/// </summary>
[ApiController]
[Route("[controller]/[action]")]
[Authorize(Policy = AuthorizationPolicies.UserContext)]
public class PeopleController(IPersonManager personManager, ILogger<PeopleController> logger) : ControllerBase
{
    /// <summary>Alle personer, brugeren selv først, med alder og det, personen er for brugeren, og om Læring og hukommelse er slået til.</summary>
    [HttpGet]
    public async Task<ActionResult<GetAllPeopleResponseDto>> GetAll(CancellationToken cancellationToken) =>
        Ok((await personManager.GetOverviewAsync(UserContext.RequireUserId(User), cancellationToken)).ToGetAllPeopleResponseDto());

    /// <summary>Én person med oplysningerne og relationerne set fra personen.</summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<GetByIdPeopleResponseDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var person = await personManager.GetAsync(UserContext.RequireUserId(User), id, cancellationToken);
        return person is null ? NotFound() : Ok(person.Fill(new GetByIdPeopleResponseDto()));
    }

    /// <summary>
    /// Opretter en person med de første oplysninger og evt. relationen til brugeren selv (RelationToSelf). 409, når registret har 500 personer,
    /// eller når RelationToSelf er sat, og brugeren ikke har markeret sig selv.
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<CreatePeopleResponseDto>> Create(CreatePeopleRequestDto request, CancellationToken cancellationToken)
    {
        var result = await personManager.CreateAsync(UserContext.RequireUserId(User), request.ToCreatePersonDto(), cancellationToken);
        if (result.Outcome != PeopleOutcome.Success)
        {
            return Rejected(result);
        }

        logger.LogAudit("CreatePerson", $"Person:{result.Value!.Person.Id}", UserContext.Describe(User));
        return CreatedAtAction(nameof(GetById), new { id = result.Value.Person.Id }, result.Value.Fill(new CreatePeopleResponseDto()));
    }

    /// <summary>Retter navn, kaldenavne, køn, fødselsdato og Det er mig. Oplysninger og relationer rettes for sig.</summary>
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<UpdatePeopleResponseDto>> Update(Guid id, UpdatePeopleRequestDto request, CancellationToken cancellationToken)
    {
        var result = await personManager.UpdateAsync(UserContext.RequireUserId(User), id, request.ToSavePersonDto(), cancellationToken);
        if (result.Outcome != PeopleOutcome.Success)
        {
            return Rejected(result);
        }

        logger.LogAudit("UpdatePerson", $"Person:{id}", UserContext.Describe(User));
        return Ok(result.Value!.Fill(new UpdatePeopleResponseDto()));
    }

    /// <summary>Sletter personen med oplysningerne og relationerne.</summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        if (!await personManager.DeleteAsync(UserContext.RequireUserId(User), id, cancellationToken))
        {
            return NotFound();
        }

        logger.LogAudit("DeletePerson", $"Person:{id}", UserContext.Describe(User));
        return NoContent();
    }

    /// <summary>
    /// Tilføjer en oplysning eller en teknisk note (Kind, step 78). 409, når den allerede står på personen, eller personen har 200 oplysninger eller 50
    /// tekniske noter.
    /// </summary>
    [HttpPost("{id:guid}")]
    public async Task<ActionResult<AddFactPeopleResponseDto>> AddFact(Guid id, AddFactPeopleRequestDto request, CancellationToken cancellationToken)
    {
        var result = await personManager.AddFactAsync(UserContext.RequireUserId(User), id, request.Text, PersonFactSource.User,
            request.ToPersonFactKind(), cancellationToken);
        if (result.Outcome != PeopleOutcome.Success)
        {
            return Rejected(result);
        }

        logger.LogAudit("AddPersonFact", $"PersonFact:{result.Value!.Id}", UserContext.Describe(User));
        return Ok(result.Value.Fill(new AddFactPeopleResponseDto()));
    }

    /// <summary>Retter en oplysning eller en teknisk note. 409, når en anden af samme slags på personen har samme tekst.</summary>
    [HttpPut("{id:guid}/{factId:guid}")]
    public async Task<ActionResult<UpdateFactPeopleResponseDto>> UpdateFact(Guid id, Guid factId, UpdateFactPeopleRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await personManager.UpdateFactAsync(UserContext.RequireUserId(User), id, factId, request.Text, cancellationToken);
        if (result.Outcome != PeopleOutcome.Success)
        {
            return Rejected(result);
        }

        logger.LogAudit("UpdatePersonFact", $"PersonFact:{factId}", UserContext.Describe(User));
        return Ok(result.Value!.Fill(new UpdateFactPeopleResponseDto()));
    }

    /// <summary>Sletter en oplysning eller en teknisk note.</summary>
    [HttpDelete("{id:guid}/{factId:guid}")]
    public async Task<IActionResult> DeleteFact(Guid id, Guid factId, CancellationToken cancellationToken)
    {
        if (!await personManager.DeleteFactAsync(UserContext.RequireUserId(User), id, factId, cancellationToken))
        {
            return NotFound();
        }

        logger.LogAudit("DeletePersonFact", $"PersonFact:{factId}", UserContext.Describe(User));
        return NoContent();
    }

    /// <summary>
    /// Tilføjer "OtherPersonId er Type for personen", fx at Jonas (OtherPersonId) er Sofies far (Parent). 400 for en relation til personen selv,
    /// 404, når en af personerne ikke findes, og 409, når de to allerede har en relation.
    /// </summary>
    [HttpPost("{id:guid}")]
    public async Task<ActionResult<AddRelationPeopleResponseDto>> AddRelation(Guid id, AddRelationPeopleRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await personManager.AddRelationAsync(UserContext.RequireUserId(User), id, request.OtherPersonId!.Value,
            request.ToPersonRelationType(), request.Label, cancellationToken);
        if (result.Outcome != PeopleOutcome.Success)
        {
            return Rejected(result);
        }

        logger.LogAudit("AddPersonRelation", $"PersonRelation:{result.Value!.Id}", UserContext.Describe(User));
        return Ok(result.Value.Fill(new AddRelationPeopleResponseDto()));
    }

    [HttpDelete("{id:guid}/{relationId:guid}")]
    public async Task<IActionResult> DeleteRelation(Guid id, Guid relationId, CancellationToken cancellationToken)
    {
        if (!await personManager.DeleteRelationAsync(UserContext.RequireUserId(User), id, relationId, cancellationToken))
        {
            return NotFound();
        }

        logger.LogAudit("DeletePersonRelation", $"PersonRelation:{relationId}", UserContext.Describe(User));
        return NoContent();
    }

    /// <summary>Sletter hele personregistret (Indstillinger → Privatliv og data).</summary>
    [HttpDelete]
    public async Task<ActionResult<DeleteAllPeopleResponseDto>> DeleteAll(CancellationToken cancellationToken)
    {
        var userId = UserContext.RequireUserId(User);
        var deleted = await personManager.DeleteAllAsync(userId, cancellationToken);
        logger.LogAudit("DeleteAllPeople", $"User:{userId}", UserContext.Describe(User));
        return Ok(PeopleMapper.ToDeleteAllPeopleResponseDto(deleted));
    }

    private ActionResult Rejected<T>(PeopleResultDto<T> result) where T : class
    {
        switch (result.Outcome)
        {
            case PeopleOutcome.NotFound:
                return NotFound();
            case PeopleOutcome.Conflict:
                return Problem(detail: result.Message, statusCode: StatusCodes.Status409Conflict);
            default:
                ModelState.AddModelError(result.Field ?? string.Empty, result.Message ?? "Ugyldigt input.");
                return ValidationProblem(ModelState);
        }
    }
}
