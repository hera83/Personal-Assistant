using Microsoft.AspNetCore.Mvc;
using web.Services.AssistantApi.Dtos.Common;
using web.Services.AssistantApi.Interfaces;
using web.ViewModels.Overview;
using web.ViewModels.Projects;

namespace web.Controllers;

/// <summary>
/// Overblik (step 18): de åbne opgaver med frist først, de aktive projekter og de nyeste møder og samtaler. En opgave kan krydses af her,
/// og siden vises igen (Post/Redirect/Get).
/// </summary>
public class OverviewController(IAssistantApiService assistantApi) : Controller
{
    public const string MessageKey = "Overview.Message";
    public const string ErrorKey = "Overview.Error";

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var overview = await assistantApi.GetOverviewAsync(cancellationToken);
        if (!overview.IsSuccess || overview.Value is null)
        {
            throw new InvalidOperationException($"Uventet svar fra api: {overview.Outcome}. {overview.Message}");
        }

        return View(overview.Value.ToIndexOverviewViewModel(DateOnly.FromDateTime(DateTime.Now), TempData[MessageKey] as string,
            TempData[ErrorKey] as string));
    }

    /// <summary>Kryds en opgave af. Den forsvinder fra listen, fordi Overblik kun viser åbne opgaver.</summary>
    [HttpPost]
    public async Task<IActionResult> SetTaskDone(Guid taskId, CancellationToken cancellationToken)
    {
        var result = await assistantApi.SetMeetingReportTaskDoneAsync(taskId, ProjectsViewModelMapper.ToSetReportTaskDoneRequestDto(true), cancellationToken);
        switch (result.Outcome)
        {
            case ApiOutcome.NotFound:
                TempData[ErrorKey] = "Opgaven findes ikke længere.";
                break;
            case ApiOutcome.Success:
                TempData[MessageKey] = "Opgaven er markeret som udført.";
                break;
            default:
                TempData[ErrorKey] = result.Message ?? "Opgaven kan ikke krydses af lige nu.";
                break;
        }

        return RedirectToAction(nameof(Index));
    }
}
