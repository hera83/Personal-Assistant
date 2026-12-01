using web.Services.AssistantApi.Interfaces;
using web.ViewModels.Connection;
using Microsoft.AspNetCore.Mvc;

namespace web.Controllers;

/// <summary>Statusfeltet i sidebaren henter forbindelsen til api herfra med JavaScript (views.md regel 3).</summary>
public class ConnectionController(IAssistantApiService assistantApi) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Status(CancellationToken cancellationToken)
    {
        var status = await assistantApi.GetStatusAsync(cancellationToken);
        return Json(status.ToStatusConnectionViewModel());
    }
}
