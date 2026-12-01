using System.Diagnostics;
using web.ViewModels.Home;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace web.Controllers;

public class HomeController : Controller
{
    /// <summary>Forsiden er assistenten (step 07).</summary>
    [HttpGet]
    public IActionResult Index() => RedirectToAction(nameof(AssistantController.Index), "Assistant");

    /// <summary>Sådan installeres appen på computer, tablet og mobil.</summary>
    [HttpGet]
    public IActionResult Install() => View();

    [AllowAnonymous]
    [IgnoreAntiforgeryToken]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorHomeViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });

    [AllowAnonymous]
    [IgnoreAntiforgeryToken]
    public IActionResult Status(int id) => View(new StatusHomeViewModel { StatusCode = id });
}
