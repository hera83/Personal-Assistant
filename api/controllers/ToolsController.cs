using api.Dtos.Tools;
using api.Infrastructure.Authentication;
using api.Infrastructure.Logging;
using api.Managers.Tools.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace api.Controllers;

/// <summary>Værktøjerne og tilladelserne (siden Funktioner i web, tools.md regel 8).</summary>
[ApiController]
[Route("[controller]/[action]")]
[Authorize(Policy = AuthorizationPolicies.UserContext)]
public class ToolsController(IToolManager toolManager, ILogger<ToolsController> logger) : ControllerBase
{
    /// <summary>Alle værktøjer med brugerens tilladelser.</summary>
    [HttpGet]
    public async Task<ActionResult<List<GetAllToolsResponseDto>>> GetAll(CancellationToken cancellationToken) =>
        Ok((await toolManager.GetToolsAsync(UserContext.RequireUserId(User), cancellationToken)).ToGetAllToolsResponseDtos());

    /// <summary>Gemmer brugerens tilladelser (Allow, Ask eller Off). Et valg, der er det samme som standarden, gemmes ikke.</summary>
    [HttpPut]
    public async Task<ActionResult<List<UpdatePermissionsToolsResponseDto>>> UpdatePermissions(UpdatePermissionsToolsRequestDto request,
        CancellationToken cancellationToken)
    {
        var userId = UserContext.RequireUserId(User);
        var result = await toolManager.UpdatePermissionsAsync(userId, request.ToUpdateToolPermissionDtos(), cancellationToken);
        if (result.UnknownTools.Count > 0)
        {
            return UnknownTools(result.UnknownTools);
        }

        // Tilladelserne afgør, om værktøjer, der ændrer noget, kører uden bekræftelse, så ændringer står i adgangsloggen.
        logger.LogAudit("UpdateToolPermissions", $"User:{userId}", UserContext.Describe(User));
        return Ok(result.Tools.ToUpdatePermissionsToolsResponseDtos());
    }

    /// <summary>Slår værktøjer fra eller til for alle brugere. Kun administratorer.</summary>
    [HttpPut]
    [Authorize(Policy = AuthorizationPolicies.AdminUser)]
    public async Task<ActionResult<List<UpdatePolicyToolsResponseDto>>> UpdatePolicy(UpdatePolicyToolsRequestDto request, CancellationToken cancellationToken)
    {
        var result = await toolManager.UpdatePolicyAsync(UserContext.RequireUserId(User), request.ToUpdateToolPolicyDtos(), cancellationToken);
        if (result.UnknownTools.Count > 0)
        {
            return UnknownTools(result.UnknownTools);
        }

        logger.LogAudit("UpdateToolPolicy", "Tools:all", UserContext.Describe(User));
        return Ok(result.Tools.ToUpdatePolicyToolsResponseDtos());
    }

    private ActionResult UnknownTools(List<string> names)
    {
        foreach (var name in names)
        {
            ModelState.AddModelError(name, $"Værktøjet {name} findes ikke.");
        }

        return ValidationProblem(ModelState);
    }
}
