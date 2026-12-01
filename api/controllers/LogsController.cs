using api.Dtos.Logs;
using api.Infrastructure.Authentication;
using api.Repositories.Logs.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace api.Controllers;

[ApiController]
[Route("[controller]/[action]")]
[Authorize(Policy = AuthorizationPolicies.MasterKeyOnly)]
public class LogsController(ILogRepository logRepository) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<SearchLogsResponseDto>> Search([FromQuery] SearchLogsRequestDto request, CancellationToken cancellationToken)
    {
        var result = await logRepository.SearchAsync(request.ToSearchLogsDto(), cancellationToken);
        return Ok(result.ToSearchLogsResponseDto());
    }
}
