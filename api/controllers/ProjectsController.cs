using api.Dtos.Projects;
using api.Infrastructure.Authentication;
using api.Infrastructure.Logging;
using api.Managers.Projects.Dtos;
using api.Managers.Projects.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace api.Controllers;

/// <summary>
/// Projekter som arbejdsrum (step 18): listen, projektet med noter, samtaler, møder, opgaver og leverancer, oprettelse med mappen
/// "Projekter/&lt;navn&gt;", rettelse, sletning (mappen i papirkurven), noter, tilknytning af samtaler og møder, projektets opgaver og
/// Overblik. Sletning står i adgangsloggen.
/// </summary>
[ApiController]
[Route("[controller]/[action]")]
[Authorize(Policy = AuthorizationPolicies.UserContext)]
public class ProjectsController(IProjectManager projectManager, ILogger<ProjectsController> logger) : ControllerBase
{
    /// <summary>Brugerens projekter sorteret efter navn med mappen og antallet af samtaler, møder og åbne opgaver.</summary>
    [HttpGet]
    public async Task<ActionResult<List<GetAllProjectsResponseDto>>> GetAll(CancellationToken cancellationToken) =>
        Ok((await projectManager.GetAllAsync(UserContext.RequireUserId(User), cancellationToken)).Select(x => x.Fill(new GetAllProjectsResponseDto())).ToList());

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<GetByIdProjectsResponseDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var workspace = await projectManager.GetAsync(UserContext.RequireUserId(User), id, cancellationToken);
        return workspace is null ? NotFound() : Ok(workspace.ToGetByIdProjectsResponseDto());
    }

    /// <summary>Opretter projektet og mappen. 400 med fejlen på feltet for et navn, der er taget eller ugyldigt som mappenavn.</summary>
    [HttpPost]
    public async Task<ActionResult<CreateProjectsResponseDto>> Create(CreateProjectsRequestDto request, CancellationToken cancellationToken)
    {
        var result = await projectManager.CreateAsync(UserContext.RequireUserId(User), request.ToSaveProjectDto(), cancellationToken);
        return result.Outcome == ProjectOutcome.Success
            ? CreatedAtAction(nameof(GetById), new { id = result.Project!.Project.Id }, result.Project.Fill(new CreateProjectsResponseDto()))
            : Rejected(result.Outcome, result.Error, result.Field);
    }

    /// <summary>Retter projektet. Et nyt navn omdøber også mappen.</summary>
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<UpdateProjectsResponseDto>> Update(Guid id, UpdateProjectsRequestDto request, CancellationToken cancellationToken)
    {
        var result = await projectManager.UpdateAsync(UserContext.RequireUserId(User), id, request.ToSaveProjectDto(), cancellationToken);
        return result.Outcome == ProjectOutcome.Success ? Ok(result.Project!.Fill(new UpdateProjectsResponseDto())) : Rejected(result.Outcome, result.Error, result.Field);
    }

    /// <summary>Sletter projektet med noterne og projektets egne opgaver og lægger mappen i papirkurven. Samtaler og møder bliver.</summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        if (!await projectManager.DeleteAsync(UserContext.RequireUserId(User), id, cancellationToken))
        {
            return NotFound();
        }

        logger.LogAudit("DeleteProject", $"Project:{id}", UserContext.Describe(User));
        return NoContent();
    }

    [HttpPost("{id:guid}")]
    public async Task<ActionResult<AddNoteProjectsResponseDto>> AddNote(Guid id, AddNoteProjectsRequestDto request, CancellationToken cancellationToken)
    {
        var result = await projectManager.AddNoteAsync(UserContext.RequireUserId(User), id, request.Text, cancellationToken);
        return result.Outcome == ProjectOutcome.Success
            ? StatusCode(StatusCodes.Status201Created, result.Note!.Fill(new AddNoteProjectsResponseDto()))
            : Rejected(result.Outcome, result.Error, nameof(request.Text));
    }

    [HttpPut("{noteId:guid}")]
    public async Task<ActionResult<UpdateNoteProjectsResponseDto>> UpdateNote(Guid noteId, UpdateNoteProjectsRequestDto request, CancellationToken cancellationToken)
    {
        var result = await projectManager.UpdateNoteAsync(UserContext.RequireUserId(User), noteId, request.Text, cancellationToken);
        return result.Outcome == ProjectOutcome.Success ? Ok(result.Note!.Fill(new UpdateNoteProjectsResponseDto())) : Rejected(result.Outcome, result.Error, nameof(request.Text));
    }

    [HttpDelete("{noteId:guid}")]
    public async Task<IActionResult> DeleteNote(Guid noteId, CancellationToken cancellationToken) =>
        await projectManager.DeleteNoteAsync(UserContext.RequireUserId(User), noteId, cancellationToken) ? NoContent() : NotFound();

    /// <summary>Knytter en samtale eller et møde til projektet (projectId) eller fjerner tilknytningen (projectId null). 400 uden præcis ét af dem.</summary>
    [HttpPost]
    public async Task<IActionResult> Link(LinkProjectsRequestDto request, CancellationToken cancellationToken)
    {
        var outcome = await projectManager.LinkAsync(UserContext.RequireUserId(User), request.ProjectId, request.ConversationId, request.MeetingId, cancellationToken);
        return outcome switch
        {
            ProjectOutcome.Success => NoContent(),
            ProjectOutcome.Invalid => Rejected(outcome, "Angiv præcis én samtale eller ét møde.", string.Empty),
            _ => NotFound()
        };
    }

    [HttpPost("{id:guid}")]
    public async Task<ActionResult<AddTaskProjectsResponseDto>> AddTask(Guid id, AddTaskProjectsRequestDto request, CancellationToken cancellationToken)
    {
        var result = await projectManager.AddTaskAsync(UserContext.RequireUserId(User), id, request.ToProjectTaskDto(), cancellationToken);
        return result.Outcome == ProjectOutcome.Success
            ? StatusCode(StatusCodes.Status201Created, result.Task!.Fill(new AddTaskProjectsResponseDto(), new Dictionary<Guid, string>(), null))
            : Rejected(result.Outcome, result.Error, result.Field);
    }

    /// <summary>Overblik: de nyeste samtaler og møder, åbne opgaver med frist først og de aktive projekter.</summary>
    [HttpGet]
    public async Task<ActionResult<GetOverviewProjectsResponseDto>> GetOverview(CancellationToken cancellationToken) =>
        Ok((await projectManager.GetOverviewAsync(UserContext.RequireUserId(User), cancellationToken)).ToGetOverviewProjectsResponseDto());

    private ActionResult Rejected(ProjectOutcome outcome, string? error, string? field)
    {
        if (outcome == ProjectOutcome.NotFound)
        {
            return NotFound();
        }

        ModelState.AddModelError(field ?? string.Empty, error ?? "Ugyldig forespørgsel.");
        return ValidationProblem(ModelState);
    }
}
