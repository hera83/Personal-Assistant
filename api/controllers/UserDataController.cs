using api.Dtos.UserData;
using api.Infrastructure.Authentication;
using api.Infrastructure.Logging;
using api.Managers.UserData.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace api.Controllers;

/// <summary>Sletter alle en brugers data. Kaldes af web, når en administrator sletter brugeren.</summary>
[ApiController]
[Route("[controller]/[action]")]
[Authorize(Policy = AuthorizationPolicies.AdminUser)]
public class UserDataController(IUserDataManager userDataManager, ILogger<UserDataController> logger) : ControllerBase
{
    [HttpDelete("{userId:guid}")]
    public async Task<ActionResult<DeleteUserDataResponseDto>> Delete(Guid userId, CancellationToken cancellationToken)
    {
        var deleted = await userDataManager.DeleteAllAsync(userId, cancellationToken);
        logger.LogAudit("DeleteUserData", $"User:{userId}", UserContext.Describe(User));
        return Ok(deleted.ToDeleteUserDataResponseDto());
    }
}
