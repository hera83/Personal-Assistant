using api.Dtos.Keys;
using api.Infrastructure.Authentication;
using api.Infrastructure.Logging;
using api.Repositories.ApiKeys.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace api.Controllers;

[ApiController]
[Route("[controller]/[action]")]
[Authorize(Policy = AuthorizationPolicies.MasterKeyOnly)]
public class KeysController(IApiKeyRepository apiKeyRepository, ILogger<KeysController> logger) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<GetAllKeysResponseDto>>> GetAll(CancellationToken cancellationToken)
    {
        var keys = await apiKeyRepository.GetAllAsync(cancellationToken);
        return Ok(keys.ToGetAllKeysResponseDtos());
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<GetByIdKeysResponseDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var key = await apiKeyRepository.GetByIdAsync(id, cancellationToken);
        if (key is null)
        {
            return NotFound();
        }

        return Ok(key.ToGetByIdKeysResponseDto());
    }

    [HttpPost]
    public async Task<ActionResult<CreateKeysResponseDto>> Create(CreateKeysRequestDto request, CancellationToken cancellationToken)
    {
        var issued = await apiKeyRepository.CreateAsync(request.ToCreateApiKeyDto(), cancellationToken);
        logger.LogAudit("CreateApiKey", $"ApiKey:{issued.ApiKey.Id}", UserContext.Describe(User));
        return CreatedAtAction(nameof(GetById), new { id = issued.ApiKey.Id }, issued.ToCreateKeysResponseDto());
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<UpdateKeysResponseDto>> Update(Guid id, UpdateKeysRequestDto request, CancellationToken cancellationToken)
    {
        var key = await apiKeyRepository.UpdateAsync(id, request.ToUpdateApiKeyDto(), cancellationToken);
        if (key is null)
        {
            return NotFound();
        }

        logger.LogAudit("UpdateApiKey", $"ApiKey:{id}", UserContext.Describe(User));

        return Ok(key.ToUpdateKeysResponseDto());
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        if (!await apiKeyRepository.DeleteAsync(id, cancellationToken))
        {
            return NotFound();
        }

        logger.LogAudit("DeleteApiKey", $"ApiKey:{id}", UserContext.Describe(User));
        return NoContent();
    }

    [HttpPost("{id:guid}")]
    public async Task<ActionResult<RolloverKeysResponseDto>> Rollover(Guid id, CancellationToken cancellationToken)
    {
        var issued = await apiKeyRepository.RolloverAsync(id, cancellationToken);
        if (issued is null)
        {
            return NotFound();
        }

        logger.LogAudit("RolloverApiKey", $"ApiKey:{id}", UserContext.Describe(User));

        return Ok(issued.ToRolloverKeysResponseDto());
    }
}
