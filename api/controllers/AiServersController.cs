using api.Dtos.AiServers;
using api.Infrastructure.Authentication;
using api.Infrastructure.Logging;
using api.Managers.AiServers.Dtos;
using api.Managers.AiServers.Interfaces;
using api.Managers.Connections.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace api.Controllers;

/// <summary>
/// AI-servere og deres modeller (aiservers.md og connections.md). Kun administratorer (bruger-kontekst med rollen Admin).
/// Alle ændringer, tests og handlinger står i adgangsloggen (connections.md regel 8).
/// </summary>
[ApiController]
[Route("[controller]/[action]")]
[Authorize(Policy = AuthorizationPolicies.AdminUser)]
public class AiServersController(
    IAiServerManager aiServerManager,
    IConnectionsManager connectionsManager,
    ILogger<AiServersController> logger) : ControllerBase
{
    private const string InvalidBaseUrlMessage = "Adressen skal være en http- eller https-adresse uden brugernavn og adgangskode, fx http://server:11434.";

    [HttpGet]
    public ActionResult<List<GetTypesAiServersResponseDto>> GetTypes() =>
        Ok(aiServerManager.GetServerTypes().ToGetTypesAiServersResponseDtos());

    [HttpGet]
    public async Task<ActionResult<List<GetAllAiServersResponseDto>>> GetAll(CancellationToken cancellationToken)
    {
        var servers = await aiServerManager.GetAllAsync(cancellationToken);
        return Ok(servers.ToGetAllAiServersResponseDtos());
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<GetByIdAiServersResponseDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var server = await aiServerManager.GetByIdAsync(id, cancellationToken);
        return server is null ? NotFound() : Ok(server.ToGetByIdAiServersResponseDto());
    }

    /// <summary>Find automatisk: prøver alle servertyper på adressen og foreslår dem, der svarer.</summary>
    [HttpPost]
    public async Task<ActionResult<DetectAiServersResponseDto>> Detect(DetectAiServersRequestDto request, CancellationToken cancellationToken)
    {
        var suggestions = await aiServerManager.DetectAsync(request.BaseUrl, request.ApiKey, cancellationToken);
        if (suggestions is null)
        {
            ModelState.AddModelError(nameof(request.BaseUrl), InvalidBaseUrlMessage);
            return ValidationProblem(ModelState);
        }

        logger.LogAudit("DetectAiServer", "AiServer:-", UserContext.Describe(User));
        return Ok(suggestions.ToDetectAiServersResponseDto());
    }

    [HttpPost]
    public async Task<ActionResult<CreateAiServersResponseDto>> Create(CreateAiServersRequestDto request, CancellationToken cancellationToken)
    {
        var result = await aiServerManager.CreateAsync(request.ToCreateAiServerDto(), cancellationToken);
        if (result.Server is null)
        {
            return SaveFailed(result.Outcome);
        }

        logger.LogAudit("CreateAiServer", $"AiServer:{result.Server.Server.Id}", UserContext.Describe(User));
        return CreatedAtAction(nameof(GetById), new { id = result.Server.Server.Id }, result.Server.ToCreateAiServersResponseDto());
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<UpdateAiServersResponseDto>> Update(Guid id, UpdateAiServersRequestDto request, CancellationToken cancellationToken)
    {
        var result = await aiServerManager.UpdateAsync(id, request.ToUpdateAiServerDto(), cancellationToken);
        if (result.Server is null)
        {
            return SaveFailed(result.Outcome);
        }

        logger.LogAudit("UpdateAiServer", $"AiServer:{id}", UserContext.Describe(User));
        return Ok(result.Server.ToUpdateAiServersResponseDto());
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var result = await aiServerManager.DeleteAsync(id, cancellationToken);
        if (result == DeleteAiServerResult.Deleted)
        {
            logger.LogAudit("DeleteAiServer", $"AiServer:{id}", UserContext.Describe(User));
        }

        return result switch
        {
            DeleteAiServerResult.Deleted => NoContent(),
            DeleteAiServerResult.OperationActive => Problem(statusCode: StatusCodes.Status409Conflict,
                detail: "Serveren har en modeloperation i kø eller i gang. Annullér den, eller vent til den er færdig."),
            DeleteAiServerResult.UsedByRole => Problem(statusCode: StatusCodes.Status409Conflict,
                detail: "En model på serveren bruges i en modelrolle. Vælg en anden model til rollen først."),
            _ => NotFound()
        };
    }

    /// <summary>Test forbindelse: kalder serveren og gemmer resultatet som status. Svarer 200, også når serveren ikke svarer.</summary>
    [HttpPost("{id:guid}")]
    public async Task<ActionResult<TestAiServersResponseDto>> Test(Guid id, CancellationToken cancellationToken)
    {
        var result = await connectionsManager.TestAiServerAsync(id, cancellationToken);
        if (result is null)
        {
            return NotFound();
        }

        logger.LogAudit("TestAiServer", $"AiServer:{id}", UserContext.Describe(User));
        return Ok(result.ToTestAiServersResponseDto());
    }

    /// <summary>Modeloversigten: modellerne på serveren flettet med de aktiverede. 502/504, når serveren ikke svarer.</summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<GetModelsAiServersResponseDto>> GetModels(Guid id, CancellationToken cancellationToken)
    {
        var overview = await aiServerManager.GetModelOverviewAsync(id, cancellationToken);
        return overview is null ? NotFound() : Ok(overview.ToGetModelsAiServersResponseDto());
    }

    /// <summary>De aktiverede modeller på serveren, uden kald til serveren.</summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<List<GetEnabledModelsAiServersResponseDto>>> GetEnabledModels(Guid id, CancellationToken cancellationToken)
    {
        var models = await aiServerManager.GetEnabledModelsAsync(id, cancellationToken);
        return models is null ? NotFound() : Ok(models.ToGetEnabledModelsAiServersResponseDtos());
    }

    /// <summary>Én aktiveret model. id er modellens id i appen.</summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<GetEnabledModelAiServersResponseDto>> GetEnabledModel(Guid id, CancellationToken cancellationToken)
    {
        var model = await aiServerManager.GetEnabledModelAsync(id, cancellationToken);
        return model is null ? NotFound() : Ok(model.ToGetEnabledModelAiServersResponseDto());
    }

    /// <summary>Aktiverer en model på serveren, så assistenten må bruge den. id er serverens id.</summary>
    [HttpPost("{id:guid}")]
    public async Task<ActionResult<EnableModelAiServersResponseDto>> EnableModel(Guid id, EnableModelAiServersRequestDto request, CancellationToken cancellationToken)
    {
        var result = await aiServerManager.EnableModelAsync(id, request.ModelName, request.Capabilities, cancellationToken);
        if (result.Model is not null)
        {
            logger.LogAudit("EnableAiModel", $"AiServerModel:{result.Model.Id}", UserContext.Describe(User));
            return Ok(result.Model.ToEnableModelAiServersResponseDto());
        }

        if (result.Outcome == EnableModelOutcome.ModelNotOnServer)
        {
            ModelState.AddModelError(nameof(request.ModelName), "Modellen findes ikke på serveren.");
            return ValidationProblem(ModelState);
        }

        return result.Outcome == EnableModelOutcome.AlreadyEnabled
            ? Problem(statusCode: StatusCodes.Status409Conflict, detail: "Modellen er allerede aktiveret.")
            : NotFound();
    }

    /// <summary>Evner sat i hånden eller hentet fra serveren igen, og VRAM-forbrug sat i hånden. id er modellens id i appen.</summary>
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<UpdateEnabledModelAiServersResponseDto>> UpdateEnabledModel(Guid id, UpdateEnabledModelAiServersRequestDto request,
        CancellationToken cancellationToken)
    {
        var model = await aiServerManager.UpdateEnabledModelAsync(id, request.ToUpdateEnabledModelDto(), cancellationToken);
        if (model is null)
        {
            return NotFound();
        }

        logger.LogAudit("UpdateAiModel", $"AiServerModel:{id}", UserContext.Describe(User));
        return Ok(model.ToUpdateEnabledModelAiServersResponseDto());
    }

    /// <summary>Deaktiverer modellen i appen. Modellen på serveren røres ikke. id er modellens id i appen.</summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DisableModel(Guid id, CancellationToken cancellationToken)
    {
        var result = await aiServerManager.DisableModelAsync(id, cancellationToken);
        if (result == DisableModelResult.Disabled)
        {
            logger.LogAudit("DisableAiModel", $"AiServerModel:{id}", UserContext.Describe(User));
        }

        return result switch
        {
            DisableModelResult.Disabled => NoContent(),
            DisableModelResult.InUse => Problem(statusCode: StatusCodes.Status409Conflict,
                detail: "Modellen bruges i en modelrolle. Vælg en anden model til rollen, før den deaktiveres."),
            _ => NotFound()
        };
    }

    /// <summary>Serverens GPU-profil: GPU'erne, reserveret VRAM, KV-cache-type, samtidige forespørgsler og sikkerhedsmargen.</summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<GetGpuProfileAiServersResponseDto>> GetGpuProfile(Guid id, CancellationToken cancellationToken)
    {
        var profile = await aiServerManager.GetGpuProfileAsync(id, cancellationToken);
        return profile is null ? NotFound() : Ok(profile.ToGetGpuProfileAiServersResponseDto());
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<UpdateGpuProfileAiServersResponseDto>> UpdateGpuProfile(Guid id, UpdateGpuProfileAiServersRequestDto request,
        CancellationToken cancellationToken)
    {
        var (outcome, profile) = await aiServerManager.UpdateGpuProfileAsync(id, request.ToUpdateGpuProfileDto(), cancellationToken);
        if (outcome == UpdateGpuProfileOutcome.InvalidKvCacheType)
        {
            ModelState.AddModelError(nameof(request.KvCacheType), "KV-cache-typen skal være f16, q8_0 eller q4_0.");
            return ValidationProblem(ModelState);
        }

        if (profile is null)
        {
            return NotFound();
        }

        logger.LogAudit("UpdateGpuProfile", $"AiServer:{id}", UserContext.Describe(User));
        return Ok(profile.ToUpdateGpuProfileAiServersResponseDto());
    }

    /// <summary>Fjerner en model fra serverens VRAM. Kræver Tillad modeladministration. id er serverens id.</summary>
    [HttpPost("{id:guid}")]
    public async Task<IActionResult> UnloadModel(Guid id, UnloadModelAiServersRequestDto request, CancellationToken cancellationToken)
    {
        var result = await aiServerManager.UnloadModelAsync(id, request.ModelName, cancellationToken);
        if (result == ModelActionResult.Success)
        {
            logger.LogAudit("UnloadAiModel", $"AiServer:{id}", UserContext.Describe(User));
        }

        return result switch
        {
            ModelActionResult.Success => NoContent(),
            ModelActionResult.ManagementDisabled => ManagementDisabled(),
            ModelActionResult.NotSupported => Problem(statusCode: StatusCodes.Status409Conflict, detail: "Servertypen kan ikke fjerne modeller fra VRAM."),
            _ => NotFound()
        };
    }

    /// <summary>Lægger en download, opdatering eller sletning af en model i kø. ModelOperationWorker kører den. id er serverens id.</summary>
    [HttpPost("{id:guid}")]
    public async Task<ActionResult<StartOperationAiServersResponseDto>> StartOperation(Guid id, StartOperationAiServersRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await aiServerManager.StartOperationAsync(id, request.ToStartModelOperationDto(UserContext.RequireUserId(User)), cancellationToken);
        if (result.Operation is not null)
        {
            logger.LogAudit("StartModelOperation", $"ModelOperation:{result.Operation.Id}", UserContext.Describe(User));
            return Accepted(result.Operation.ToStartOperationAiServersResponseDto());
        }

        switch (result.Outcome)
        {
            case StartOperationOutcome.InvalidModelName:
                ModelState.AddModelError(nameof(request.ModelName), "Modelnavnet er ugyldigt. Skriv navn og tag, fx smollm2:135m.");
                return ValidationProblem(ModelState);
            case StartOperationOutcome.ModelNotOnServer:
                ModelState.AddModelError(nameof(request.ModelName), "Modellen findes ikke på serveren.");
                return ValidationProblem(ModelState);
            case StartOperationOutcome.ConfirmationMismatch:
                ModelState.AddModelError(nameof(request.ConfirmModelName), "Skriv modellens navn præcis, som det står, for at bekræfte sletningen.");
                return ValidationProblem(ModelState);
        }

        return result.Outcome switch
        {
            StartOperationOutcome.ManagementDisabled => ManagementDisabled(),
            StartOperationOutcome.NotSupported => Problem(statusCode: StatusCodes.Status409Conflict, detail: "Servertypen kan ikke den handling."),
            StartOperationOutcome.ModelEnabled => Problem(statusCode: StatusCodes.Status409Conflict,
                detail: "Modellen er aktiveret i appen. Deaktivér den, før den slettes."),
            StartOperationOutcome.AlreadyActive => Problem(statusCode: StatusCodes.Status409Conflict,
                detail: "Der er allerede en operation i kø eller i gang for modellen."),
            _ => NotFound()
        };
    }

    /// <summary>Serverens seneste 20 modeloperationer, nyeste først. id er serverens id.</summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<List<GetOperationsAiServersResponseDto>>> GetOperations(Guid id, CancellationToken cancellationToken)
    {
        var operations = await aiServerManager.GetOperationsAsync(id, cancellationToken);
        return operations is null ? NotFound() : Ok(operations.ToGetOperationsAiServersResponseDtos());
    }

    /// <summary>Annullerer en operation. En operation i kø annulleres med det samme, en operation i gang inden for få sekunder. id er operationens id.</summary>
    [HttpPost("{id:guid}")]
    public async Task<IActionResult> CancelOperation(Guid id, CancellationToken cancellationToken)
    {
        if (!await aiServerManager.CancelOperationAsync(id, cancellationToken))
        {
            return NotFound();
        }

        logger.LogAudit("CancelModelOperation", $"ModelOperation:{id}", UserContext.Describe(User));
        return NoContent();
    }

    private ActionResult SaveFailed(SaveAiServerOutcome outcome)
    {
        switch (outcome)
        {
            case SaveAiServerOutcome.UnknownServerType:
                ModelState.AddModelError("ServerType", "Ukendt servertype.");
                return ValidationProblem(ModelState);
            case SaveAiServerOutcome.InvalidBaseUrl:
                ModelState.AddModelError("BaseUrl", InvalidBaseUrlMessage);
                return ValidationProblem(ModelState);
            default:
                return NotFound();
        }
    }

    private ObjectResult ManagementDisabled() =>
        Problem(statusCode: StatusCodes.Status409Conflict, detail: "Tillad modeladministration er slået fra på serveren.");
}
