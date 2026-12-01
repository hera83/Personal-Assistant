using api.Dtos.Health;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace api.Controllers;

[ApiController]
[Route("[controller]/[action]")]
[AllowAnonymous]
public class HealthController : ControllerBase
{
    [HttpGet]
    public ActionResult<GetHealthResponseDto> Get() =>
        Ok(HealthMapper.ToGetHealthResponseDto("Healthy", DateTime.UtcNow));
}
