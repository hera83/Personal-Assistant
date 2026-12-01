using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using web.Extensions;
using web.Infrastructure.Authentication;
using web.Services.AssistantApi.Dtos.Common;
using web.Services.AssistantApi.Interfaces;
using web.ViewModels.McpServers;

namespace web.Controllers;

/// <summary>
/// Indstillinger → MCP-servere: eksterne MCP-servere, Test forbindelse, som henter værktøjslisten, og hvilke værktøjer assistenten må bruge.
/// Al logik ligger i api (McpServersController), som også fører adgangsloggen. Kun administratorer.
/// </summary>
[Authorize(Policy = AuthorizationPolicies.AdminOnly)]
public class McpServersController(IAssistantApiService assistantApi) : Controller
{
    private const string MessageKey = "McpServers.Message";
    private const string ErrorKey = "McpServers.Error";

    private static readonly string[] ServerFields =
        [nameof(EditMcpServersViewModel.Name), nameof(EditMcpServersViewModel.BaseUrl), nameof(EditMcpServersViewModel.NewApiKey),
         nameof(EditMcpServersViewModel.RequestTimeoutSeconds)];

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var servers = await assistantApi.GetMcpServersAsync(cancellationToken);
        return View(Value(servers).ToIndexMcpServersViewModel(TempData[MessageKey] as string, TempData[ErrorKey] as string));
    }

    [HttpGet]
    public IActionResult Create() => View(new CreateMcpServersViewModel());

    /// <summary>Gemmer serveren og kører Test forbindelse med det samme, så værktøjerne kan vælges på næste side.</summary>
    [HttpPost]
    public async Task<IActionResult> Create(CreateMcpServersViewModel model, CancellationToken cancellationToken)
    {
        if (ModelState.IsValid)
        {
            var result = await assistantApi.CreateMcpServerAsync(model.ToCreateMcpServerRequestDto(), cancellationToken);
            if (result.Outcome != ApiOutcome.BadRequest)
            {
                var server = Value(result);
                var test = Value(await assistantApi.TestMcpServerAsync(server.Id, cancellationToken));
                if (test.Ok)
                {
                    TempData[MessageKey] = $"MCP-serveren {server.Name} er tilføjet. {test.Message} Vælg de værktøjer, assistenten må bruge.";
                }
                else
                {
                    TempData[ErrorKey] = $"MCP-serveren {server.Name} er tilføjet, men forbindelsen virker ikke: {test.Message}";
                }

                return RedirectToAction(nameof(Tools), new { id = server.Id });
            }

            ModelState.AddErrors(result.Errors, [nameof(model.Name), nameof(model.BaseUrl), nameof(model.ApiKey), nameof(model.RequestTimeoutSeconds)]);
        }

        // Tokenet sendes aldrig tilbage (connections.md regel 3).
        model.ApiKeyMustBeRetyped = !string.IsNullOrWhiteSpace(model.ApiKey);
        model.ApiKey = null;
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var server = await assistantApi.GetMcpServerAsync(id, cancellationToken);
        return server.Outcome == ApiOutcome.NotFound
            ? NotFound()
            : View(Value(server).ToEditMcpServersViewModel(TempData[MessageKey] as string, TempData[ErrorKey] as string));
    }

    [HttpPost]
    public async Task<IActionResult> Edit(Guid id, EditMcpServersViewModel model, CancellationToken cancellationToken)
    {
        if (ModelState.IsValid)
        {
            var result = await assistantApi.UpdateMcpServerAsync(id, model.ToUpdateMcpServerRequestDto(), cancellationToken);
            if (result.Outcome == ApiOutcome.NotFound)
            {
                return NotFound();
            }

            if (result.Outcome != ApiOutcome.BadRequest)
            {
                Value(result);
                TempData[MessageKey] = "MCP-serveren er gemt.";
                return RedirectToAction(nameof(Edit), new { id });
            }

            ModelState.AddErrors(result.Errors, ServerFields);
        }

        // Visningsfelterne fyldes igen. Tokenet sendes aldrig tilbage (connections.md regel 3).
        var current = await assistantApi.GetMcpServerAsync(id, cancellationToken);
        if (current.Outcome == ApiOutcome.NotFound)
        {
            return NotFound();
        }

        var server = Value(current);
        model.Id = id;
        model.HasApiKey = server.HasApiKey;
        model.Status = server.ToMcpServerStatusViewModel();
        model.ApiKeyMustBeRetyped = !string.IsNullOrWhiteSpace(model.NewApiKey);
        model.NewApiKey = null;
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var server = await assistantApi.GetMcpServerAsync(id, cancellationToken);
        return server.Outcome == ApiOutcome.NotFound ? NotFound() : View(Value(server).ToDeleteMcpServersViewModel(null));
    }

    [HttpPost]
    [ActionName(nameof(Delete))]
    public async Task<IActionResult> DeleteConfirmed(Guid id, CancellationToken cancellationToken)
    {
        var result = await assistantApi.DeleteMcpServerAsync(id, cancellationToken);
        if (result.Outcome == ApiOutcome.NotFound)
        {
            return NotFound();
        }

        Ensure(result);
        TempData[MessageKey] = "MCP-serveren og dens værktøjer er fjernet.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Test forbindelse: henter værktøjslisten igen. Resultatet gemmes som serverens status i api og vises som besked.</summary>
    [HttpPost]
    public async Task<IActionResult> Test(Guid id, string? returnTo, CancellationToken cancellationToken)
    {
        var result = await assistantApi.TestMcpServerAsync(id, cancellationToken);
        if (result.Outcome == ApiOutcome.NotFound)
        {
            return NotFound();
        }

        var test = Value(result);
        if (test.Ok)
        {
            TempData[MessageKey] = test.Version is null ? test.Message : $"{test.Message} Version {test.Version}.";
        }
        else
        {
            TempData[ErrorKey] = $"Forbindelsen virker ikke: {test.Message}";
        }

        return returnTo switch
        {
            "Tools" => RedirectToAction(nameof(Tools), new { id }),
            "Edit" => RedirectToAction(nameof(Edit), new { id }),
            _ => RedirectToAction(nameof(Index))
        };
    }

    [HttpGet]
    public async Task<IActionResult> Tools(Guid id, CancellationToken cancellationToken)
    {
        var server = await assistantApi.GetMcpServerAsync(id, cancellationToken);
        var tools = await assistantApi.GetMcpToolsAsync(id, cancellationToken);
        if (server.Outcome == ApiOutcome.NotFound || tools.Outcome == ApiOutcome.NotFound)
        {
            return NotFound();
        }

        return View(Value(server).ToToolsMcpServersViewModel(Value(tools).Tools, TempData[MessageKey] as string, TempData[ErrorKey] as string));
    }

    [HttpPost]
    public async Task<IActionResult> Tools(Guid id, ToolsMcpServersViewModel model, CancellationToken cancellationToken)
    {
        if (ModelState.IsValid)
        {
            var result = await assistantApi.UpdateMcpToolsAsync(id, model.ToUpdateMcpToolsRequestDto(), cancellationToken);
            if (result.Outcome == ApiOutcome.NotFound)
            {
                return NotFound();
            }

            if (result.Outcome != ApiOutcome.BadRequest)
            {
                Value(result);
                TempData[MessageKey] = "Værktøjerne er gemt. Brugerne kan bestemme over de aktiverede under Funktioner.";
                return RedirectToAction(nameof(Tools), new { id });
            }

            ModelState.AddErrors(result.Errors);
        }

        var server = await assistantApi.GetMcpServerAsync(id, cancellationToken);
        var tools = await assistantApi.GetMcpToolsAsync(id, cancellationToken);
        if (server.Outcome == ApiOutcome.NotFound || tools.Outcome == ApiOutcome.NotFound)
        {
            return NotFound();
        }

        model.Id = id;
        model.Refill(Value(server), Value(tools).Tools);
        return View(model);
    }

    private static T Value<T>(ApiResult<T> result) =>
        result.IsSuccess && result.Value is not null ? result.Value : throw new InvalidOperationException($"Uventet svar fra api: {result.Outcome}. {result.Message}");

    private static void Ensure(ApiResult result)
    {
        if (!result.IsSuccess)
        {
            throw new InvalidOperationException($"Uventet svar fra api: {result.Outcome}. {result.Message}");
        }
    }
}
