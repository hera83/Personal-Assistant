using api.Dtos.Me;
using api.Infrastructure.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace api.Controllers;

/// <summary>Viser den bruger-kontekst, kaldet har. Bruges til at tjekke forbindelsen fra web og i Swagger UI.</summary>
[ApiController]
[Route("[controller]/[action]")]
[Authorize(Policy = AuthorizationPolicies.UserContext)]
public class MeController : ControllerBase
{
    [HttpGet]
    public ActionResult<GetMeResponseDto> Get() =>
        Ok(MeMapper.ToGetMeResponseDto(UserContext.RequireUserId(User), UserContext.IsAdmin(User)));
}
