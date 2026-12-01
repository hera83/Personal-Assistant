using api.Dtos.ModelRoles;
using api.Infrastructure.Authentication;
using api.Infrastructure.Logging;
using api.Managers.AiServers.Dtos;
using api.Managers.AiServers.Interfaces;
using api.Managers.Embeddings.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace api.Controllers;

/// <summary>
/// Modelrollerne (Samtale, Hukommelse, Embeddings og Dokumentproduktion), VRAM-budgettet pr. server og Test modeller
/// (aiservers.md, Modelroller) og status for embeddings til søgning (step 25). Kun administratorer.
/// </summary>
[ApiController]
[Route("[controller]/[action]")]
[Authorize(Policy = AuthorizationPolicies.AdminUser)]
public class ModelRolesController(IAiServerManager aiServerManager, IEmbeddingManager embeddingManager, ILogger<ModelRolesController> logger)
    : ControllerBase
{
    /// <summary>Rollerne med valg, største mulige kontekstvindue og advarsler, de aktiverede modeller og budgettet pr. server.</summary>
    [HttpGet]
    public async Task<ActionResult<GetOverviewModelRolesResponseDto>> GetOverview(CancellationToken cancellationToken)
    {
        var overview = await aiServerManager.GetRolesOverviewAsync(cancellationToken);
        return Ok(overview.ToGetOverviewModelRolesResponseDto());
    }

    /// <summary>
    /// Gemmer alle roller. Fejl står pr. rolle i errors (nøglen er rollen): modellen skal have evnen til rollen,
    /// kontekstvinduet må ikke overstige modellens maksimum, og modellerne skal passe i VRAM på serveren.
    /// </summary>
    [HttpPut]
    public async Task<ActionResult<SaveModelRolesResponseDto>> Save(SaveModelRolesRequestDto request, CancellationToken cancellationToken)
    {
        var result = await aiServerManager.SaveRolesAsync(request.ToSetModelRoleDtos(), cancellationToken);
        if (result.Outcome == SaveRolesOutcome.Invalid)
        {
            foreach (var (role, messages) in result.Errors)
            {
                foreach (var message in messages)
                {
                    ModelState.AddModelError(role, message);
                }
            }

            return ValidationProblem(ModelState);
        }

        logger.LogAudit("UpdateModelRoles", "ModelRoles:all", UserContext.Describe(User));
        return Ok(result.Overview!.ToSaveModelRolesResponseDto());
    }

    /// <summary>
    /// Embeddings til søgning (step 25): rollen Embeddings' model, om den kan bruges, og hvor mange tekster pr. type (hukommelse, samtaler,
    /// afsnit og mails) der har en embedding fra den. Kun antal, aldrig indhold. Efter et skift af model tæller den op igen fra 0.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<GetEmbeddingStatusModelRolesResponseDto>> GetEmbeddingStatus(CancellationToken cancellationToken) =>
        Ok((await embeddingManager.GetStatusAsync(cancellationToken)).ToGetEmbeddingStatusModelRolesResponseDto());

    /// <summary>
    /// Test modeller: et kort kald pr. rolle (eller kun rollen i role). Indlæser modellerne på serverne og gemmer det målte VRAM
    /// til kalibreringen. Kold indlæsning kan tage over et minut pr. model.
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<List<TestModelRolesResponseDto>>> Test([FromQuery] TestModelRolesRequestDto request, CancellationToken cancellationToken)
    {
        var results = await aiServerManager.TestRolesAsync(request.Role, cancellationToken);
        logger.LogAudit("TestModelRoles", "ModelRoles:all", UserContext.Describe(User));
        return Ok(results.ToTestModelRolesResponseDtos());
    }
}
