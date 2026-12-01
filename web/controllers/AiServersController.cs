using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using web.Extensions;
using web.Infrastructure.Authentication;
using web.Services.AssistantApi.Dtos.AiServers;
using web.Services.AssistantApi.Dtos.Common;
using web.Services.AssistantApi.Interfaces;
using web.ViewModels.AiServers;

namespace web.Controllers;

/// <summary>
/// Indstillinger → AI-servere: servere, Find automatisk, Test forbindelse, modeloversigt, aktivering og modeladministration.
/// Al logik ligger i api (AiServersController). Kun administratorer. Ændringerne logges i api's adgangslog med brugerens id.
/// </summary>
[Authorize(Policy = AuthorizationPolicies.AdminOnly)]
public class AiServersController(IAssistantApiService assistantApi) : Controller
{
    private const string MessageKey = "AiServers.Message";
    private const string ErrorKey = "AiServers.Error";

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var servers = await assistantApi.GetAiServersAsync(cancellationToken);
        return servers.Outcome == ApiOutcome.Forbidden
            ? Forbid()
            : View(Value(servers).ToIndexAiServersViewModel(TempData[MessageKey] as string, TempData[ErrorKey] as string));
    }

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        var model = new CreateAiServersViewModel();
        await FillServerTypesAsync(model, cancellationToken);
        return View(model);
    }

    /// <summary>Gemmer serveren, eller kører Find automatisk (Command = detect) eller vælger et forslag (Command = use:nr) og viser formularen igen.</summary>
    [HttpPost]
    public async Task<IActionResult> Create(CreateAiServersViewModel model, CancellationToken cancellationToken)
    {
        if (model.Command == "detect")
        {
            return await DetectAsync(model, cancellationToken);
        }

        if (model.Command?.StartsWith("use:", StringComparison.Ordinal) == true)
        {
            UseSuggestion(model, model.Command);
            return await CreateViewAsync(model, cancellationToken);
        }

        await ValidateAddressAsync(model.ServerType, model.BaseUrl, cancellationToken);
        if (!ModelState.IsValid)
        {
            return await CreateViewAsync(model, cancellationToken);
        }

        var result = await assistantApi.CreateAiServerAsync(model.ToCreateAiServerRequestDto(), cancellationToken);
        if (result.Outcome == ApiOutcome.BadRequest)
        {
            ModelState.AddErrors(result.Errors);
            return await CreateViewAsync(model, cancellationToken);
        }

        var server = Value(result);
        TempData[MessageKey] = $"Serveren {server.Name} er tilføjet. Aktivér de modeller, assistenten må bruge.";
        return RedirectToAction(nameof(Models), new { id = server.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var server = await assistantApi.GetAiServerAsync(id, cancellationToken);
        if (server.Outcome == ApiOutcome.NotFound)
        {
            return NotFound();
        }

        var model = Value(server).ToEditAiServersViewModel();
        model.Message = TempData[MessageKey] as string;
        model.Error = TempData[ErrorKey] as string;
        await FillServerTypesAsync(model, cancellationToken);
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(Guid id, EditAiServersViewModel model, CancellationToken cancellationToken)
    {
        await ValidateAddressAsync(model.ServerType, model.BaseUrl, cancellationToken);
        if (ModelState.IsValid)
        {
            var result = await assistantApi.UpdateAiServerAsync(id, model.ToUpdateAiServerRequestDto(), cancellationToken);
            if (result.Outcome == ApiOutcome.NotFound)
            {
                return NotFound();
            }

            if (result.IsSuccess)
            {
                TempData[MessageKey] = "Serveren er gemt.";
                return RedirectToAction(nameof(Edit), new { id });
            }

            ModelState.AddErrors(result.Errors);
        }

        // Visningsfelterne fyldes igen. Nøglen sendes aldrig tilbage (connections.md regel 3).
        var server = await assistantApi.GetAiServerAsync(id, cancellationToken);
        if (server.Outcome == ApiOutcome.NotFound)
        {
            return NotFound();
        }

        var current = Value(server);
        model.HasApiKey = current.HasApiKey;
        model.TypeDisplayName = current.TypeDisplayName;
        model.Status = current.ToServerStatusViewModel();
        model.NewApiKey = null;
        await FillServerTypesAsync(model, cancellationToken);
        return View(model);
    }

    /// <summary>Fanen GPU: serverens grafikkort og de indstillinger, der påvirker VRAM (step 06).</summary>
    [HttpGet]
    public async Task<IActionResult> Gpu(Guid id, CancellationToken cancellationToken)
    {
        var server = await assistantApi.GetAiServerAsync(id, cancellationToken);
        var profile = await assistantApi.GetGpuProfileAsync(id, cancellationToken);
        if (server.Outcome == ApiOutcome.NotFound || profile.Outcome == ApiOutcome.NotFound)
        {
            return NotFound();
        }

        var model = Value(profile).ToGpuAiServersViewModel(Value(server));
        model.Message = TempData[MessageKey] as string;
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Gpu(Guid id, GpuAiServersViewModel model, CancellationToken cancellationToken)
    {
        if (ModelState.IsValid)
        {
            var result = await assistantApi.UpdateGpuProfileAsync(id, model.ToUpdateGpuProfileRequestDto(), cancellationToken);
            if (result.Outcome == ApiOutcome.NotFound)
            {
                return NotFound();
            }

            if (result.IsSuccess)
            {
                TempData[MessageKey] = "GPU-profilen er gemt. Se VRAM-budgettet under Modelroller.";
                return RedirectToAction(nameof(Gpu), new { id });
            }

            ModelState.AddErrors(result.Errors);
        }

        var server = await assistantApi.GetAiServerAsync(id, cancellationToken);
        if (server.Outcome == ApiOutcome.NotFound)
        {
            return NotFound();
        }

        model.FillGpuOptions(Value(server));
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var server = await assistantApi.GetAiServerAsync(id, cancellationToken);
        return server.Outcome == ApiOutcome.NotFound ? NotFound() : View(Value(server).ToDeleteAiServersViewModel());
    }

    [HttpPost]
    [ActionName(nameof(Delete))]
    public async Task<IActionResult> DeleteConfirmed(Guid id, CancellationToken cancellationToken)
    {
        var result = await assistantApi.DeleteAiServerAsync(id, cancellationToken);
        switch (result.Outcome)
        {
            case ApiOutcome.NotFound:
                return NotFound();
            case ApiOutcome.Conflict:
                var server = await assistantApi.GetAiServerAsync(id, cancellationToken);
                return server.Outcome == ApiOutcome.NotFound ? NotFound() : View(nameof(Delete), Value(server).ToDeleteAiServersViewModel(result.Message));
        }

        Ensure(result);
        TempData[MessageKey] = "Serveren er slettet.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Test forbindelse. Resultatet gemmes som serverens status i api og vises som besked.</summary>
    [HttpPost]
    public async Task<IActionResult> Test(Guid id, string? returnTo, CancellationToken cancellationToken)
    {
        var result = await assistantApi.TestAiServerAsync(id, cancellationToken);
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
            "Models" => RedirectToAction(nameof(Models), new { id }),
            "Edit" => RedirectToAction(nameof(Edit), new { id }),
            _ => RedirectToAction(nameof(Index))
        };
    }

    [HttpGet]
    public async Task<IActionResult> Models(Guid id, CancellationToken cancellationToken)
    {
        var message = TempData[MessageKey] as string;
        var error = TempData[ErrorKey] as string;
        var operations = await assistantApi.GetModelOperationsAsync(id, cancellationToken);
        if (operations.Outcome == ApiOutcome.NotFound)
        {
            return NotFound();
        }

        var overview = await assistantApi.GetAiServerModelsAsync(id, cancellationToken);
        if (overview.Outcome == ApiOutcome.NotFound)
        {
            return NotFound();
        }

        if (overview.Outcome != ApiOutcome.Unavailable)
        {
            return View(Value(overview).ToModelsAiServersViewModel(Value(operations), message, error));
        }

        // Serveren svarer ikke: vis fejlen og de aktiverede modeller, så de stadig kan deaktiveres.
        var server = await assistantApi.GetAiServerAsync(id, cancellationToken);
        var enabled = await assistantApi.GetEnabledModelsAsync(id, cancellationToken);
        if (server.Outcome == ApiOutcome.NotFound || enabled.Outcome == ApiOutcome.NotFound)
        {
            return NotFound();
        }

        return View(Value(server).ToUnavailableModelsAiServersViewModel(Value(enabled), Value(operations), overview.Message ?? "Serveren svarer ikke.",
            message, error));
    }

    /// <summary>Fremdriften for serverens operationer som JSON (js/model-operations.js).</summary>
    [HttpGet]
    public async Task<IActionResult> Operations(Guid id, CancellationToken cancellationToken)
    {
        var operations = await assistantApi.GetModelOperationsAsync(id, cancellationToken);
        return operations.Outcome == ApiOutcome.NotFound ? NotFound() : Json(Value(operations).ToOperationsAiServersViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> EnableModel(Guid id, string modelName, CancellationToken cancellationToken)
    {
        var result = await assistantApi.EnableModelAsync(id, new EnableModelRequestDto { ModelName = modelName }, cancellationToken);
        if (result.Outcome == ApiOutcome.NotFound)
        {
            return NotFound();
        }

        if (!result.IsSuccess)
        {
            TempData[ErrorKey] = Problem(result);
            return RedirectToAction(nameof(Models), new { id });
        }

        // Kan serveren ikke oplyse evnerne, skal administratoren sætte dem i hånden.
        var enabled = Value(result);
        if (enabled.Capabilities.Count == 0)
        {
            TempData[MessageKey] = $"{enabled.Name} er aktiveret. Serveren oplyser ikke modellens evner, så vælg dem her.";
            return RedirectToAction(nameof(EditModel), new { id = enabled.Id });
        }

        TempData[MessageKey] = $"{enabled.Name} er aktiveret.";
        return RedirectToAction(nameof(Models), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> DisableModel(Guid id, Guid serverId, CancellationToken cancellationToken)
    {
        var result = await assistantApi.DisableModelAsync(id, cancellationToken);
        if (result.Outcome == ApiOutcome.NotFound)
        {
            return NotFound();
        }

        if (result.IsSuccess)
        {
            TempData[MessageKey] = "Modellen er deaktiveret i appen. Den ligger stadig på serveren.";
        }
        else
        {
            TempData[ErrorKey] = Problem(result);
        }

        return RedirectToAction(nameof(Models), new { id = serverId });
    }

    [HttpGet]
    public async Task<IActionResult> EditModel(Guid id, CancellationToken cancellationToken)
    {
        var enabled = await assistantApi.GetEnabledModelAsync(id, cancellationToken);
        if (enabled.Outcome == ApiOutcome.NotFound)
        {
            return NotFound();
        }

        var server = await assistantApi.GetAiServerAsync(Value(enabled).AiServerId, cancellationToken);
        if (server.Outcome == ApiOutcome.NotFound)
        {
            return NotFound();
        }

        var model = Value(enabled).ToEditModelAiServersViewModel(Value(server));
        model.Message = TempData[MessageKey] as string;
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> EditModel(Guid id, EditModelAiServersViewModel model, CancellationToken cancellationToken)
    {
        var enabled = await assistantApi.GetEnabledModelAsync(id, cancellationToken);
        var server = enabled.IsSuccess ? await assistantApi.GetAiServerAsync(Value(enabled).AiServerId, cancellationToken) : null;
        if (enabled.Outcome == ApiOutcome.NotFound || server is null || server.Outcome == ApiOutcome.NotFound)
        {
            return NotFound();
        }

        model.FillOptions(Value(enabled), Value(server));
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await assistantApi.UpdateEnabledModelAsync(id, model.ToUpdateEnabledModelRequestDto(), cancellationToken);
        if (result.Outcome is ApiOutcome.BadRequest or ApiOutcome.Unavailable)
        {
            ModelState.AddErrors(result.Errors);
            if (result.Outcome == ApiOutcome.Unavailable)
            {
                ModelState.AddModelError(string.Empty, Problem(result));
            }

            return View(model);
        }

        if (result.Outcome == ApiOutcome.NotFound)
        {
            return NotFound();
        }

        Ensure(result);
        TempData[MessageKey] = $"{model.ModelName} er gemt.";
        return RedirectToAction(nameof(Models), new { id = model.ServerId });
    }

    [HttpPost]
    public Task<IActionResult> DownloadModel(Guid id, string? modelName, CancellationToken cancellationToken) =>
        StartOperationAsync(id, "Download", modelName, null, cancellationToken);

    [HttpPost]
    public Task<IActionResult> UpdateModel(Guid id, string modelName, CancellationToken cancellationToken) =>
        StartOperationAsync(id, "Update", modelName, null, cancellationToken);

    [HttpGet]
    public async Task<IActionResult> DeleteModel(Guid id, string model, CancellationToken cancellationToken)
    {
        var server = await assistantApi.GetAiServerAsync(id, cancellationToken);
        return server.Outcome == ApiOutcome.NotFound || string.IsNullOrWhiteSpace(model)
            ? NotFound()
            : View(Value(server).ToDeleteModelAiServersViewModel(model));
    }

    [HttpPost]
    public async Task<IActionResult> DeleteModel(Guid id, DeleteModelAiServersViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await assistantApi.StartModelOperationAsync(id,
            new StartOperationRequestDto { Kind = "Delete", ModelName = model.ModelName, ConfirmModelName = model.ConfirmModelName }, cancellationToken);
        if (result.Outcome == ApiOutcome.BadRequest)
        {
            ModelState.AddErrors(result.Errors);
            return View(model);
        }

        return OperationStarted(id, result, $"Sletningen af {model.ModelName} er startet.");
    }

    [HttpPost]
    public async Task<IActionResult> UnloadModel(Guid id, string modelName, CancellationToken cancellationToken)
    {
        var result = await assistantApi.UnloadModelAsync(id, new UnloadModelRequestDto { ModelName = modelName }, cancellationToken);
        if (result.Outcome == ApiOutcome.NotFound)
        {
            return NotFound();
        }

        if (result.IsSuccess)
        {
            TempData[MessageKey] = $"{modelName} er fjernet fra VRAM.";
        }
        else
        {
            TempData[ErrorKey] = Problem(result);
        }

        return RedirectToAction(nameof(Models), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> CancelOperation(Guid id, Guid serverId, CancellationToken cancellationToken)
    {
        var result = await assistantApi.CancelModelOperationAsync(id, cancellationToken);
        TempData[result.IsSuccess ? MessageKey : ErrorKey] = result.IsSuccess
            ? "Operationen annulleres."
            : "Operationen er allerede færdig.";
        return RedirectToAction(nameof(Models), new { id = serverId });
    }

    private async Task<IActionResult> StartOperationAsync(Guid id, string kind, string? modelName, string? confirm, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(modelName))
        {
            TempData[ErrorKey] = "Skriv modellens navn og tag, fx smollm2:135m.";
            return RedirectToAction(nameof(Models), new { id });
        }

        var result = await assistantApi.StartModelOperationAsync(id,
            new StartOperationRequestDto { Kind = kind, ModelName = modelName, ConfirmModelName = confirm }, cancellationToken);
        return OperationStarted(id, result, kind == "Download" ? $"Download af {modelName.Trim()} er startet." : $"Opdateringen af {modelName} er startet.");
    }

    private IActionResult OperationStarted(Guid id, ApiResult<ModelOperationDto> result, string message)
    {
        if (result.Outcome == ApiOutcome.NotFound)
        {
            return NotFound();
        }

        if (result.IsSuccess)
        {
            TempData[MessageKey] = message;
        }
        else
        {
            TempData[ErrorKey] = Problem(result);
        }

        return RedirectToAction(nameof(Models), new { id });
    }

    private async Task<IActionResult> DetectAsync(CreateAiServersViewModel model, CancellationToken cancellationToken)
    {
        // Find automatisk validerer kun adressen. Nøglen bruges til forsøget og sendes ikke tilbage til browseren.
        ModelState.Clear();
        model.ApiKeyMustBeRetyped = !string.IsNullOrWhiteSpace(model.ApiKey);
        if (string.IsNullOrWhiteSpace(model.BaseUrl))
        {
            ModelState.AddModelError(nameof(model.BaseUrl), "Skriv serverens adresse, fx http://server:11434.");
            return await CreateViewAsync(model, cancellationToken);
        }

        var result = await assistantApi.DetectAiServerAsync(model.ToDetectAiServerRequestDto(), cancellationToken);
        if (result.Outcome == ApiOutcome.BadRequest)
        {
            ModelState.AddErrors(result.Errors);
            return await CreateViewAsync(model, cancellationToken);
        }

        model.Detected = true;
        model.Suggestions = Value(result).ToDetectedServerViewModels();
        if (model.Suggestions.Count > 0)
        {
            UseSuggestion(model, "use:0");
        }

        return await CreateViewAsync(model, cancellationToken);
    }

    /// <summary>Udfylder servertype og adresse fra et forslag og et navn, hvis der ikke er et.</summary>
    private void UseSuggestion(CreateAiServersViewModel model, string command)
    {
        ModelState.Clear();
        model.ApiKeyMustBeRetyped = !string.IsNullOrWhiteSpace(model.ApiKey);
        model.Detected = true;
        if (!int.TryParse(command["use:".Length..], out var index) || index < 0 || index >= model.Suggestions.Count)
        {
            return;
        }

        var suggestion = model.Suggestions[index];
        model.ServerType = suggestion.ServerType;
        model.BaseUrl = suggestion.BaseUrl;
        if (string.IsNullOrWhiteSpace(model.Name) && Uri.TryCreate(suggestion.BaseUrl, UriKind.Absolute, out var uri))
        {
            model.Name = $"{suggestion.DisplayName} på {uri.Host}";
        }
    }

    private async Task<IActionResult> CreateViewAsync(CreateAiServersViewModel model, CancellationToken cancellationToken)
    {
        model.ApiKey = null;
        await FillServerTypesAsync(model, cancellationToken);
        return View(nameof(Create), model);
    }

    private async Task FillServerTypesAsync(CreateAiServersViewModel model, CancellationToken cancellationToken)
    {
        var types = Value(await assistantApi.GetAiServerTypesAsync(cancellationToken));
        model.ServerTypes = types.ToServerTypeItems(model.ServerType);
        model.AddresslessTypes = types.ToAddresslessTypes();
    }

    private async Task FillServerTypesAsync(EditAiServersViewModel model, CancellationToken cancellationToken)
    {
        var types = Value(await assistantApi.GetAiServerTypesAsync(cancellationToken));
        model.ServerTypes = types.ToServerTypeItems(model.ServerType);
        model.AddresslessTypes = types.ToAddresslessTypes();
    }

    /// <summary>Adressen kræves for alle servertyper undtagen dem, der er bygget ind i api (fx Piper).</summary>
    private async Task ValidateAddressAsync(string? serverType, string? baseUrl, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(baseUrl) || string.IsNullOrEmpty(serverType))
        {
            return;
        }

        var types = Value(await assistantApi.GetAiServerTypesAsync(cancellationToken));
        if (types.RequiresAddress(serverType))
        {
            ModelState.AddModelError(nameof(CreateAiServersViewModel.BaseUrl), "Skriv serverens adresse.");
        }
    }

    /// <summary>Beskeden fra api til brugeren: valideringsfejlene, ellers detail.</summary>
    private static string Problem(ApiResult result) =>
        result.Errors.Count > 0 ? string.Join(" ", result.Errors.SelectMany(x => x.Value)) : result.Message ?? "Handlingen kunne ikke udføres.";

    /// <summary>Værdien fra et vellykket kald. Andre udfald er programfejl her, fordi de forventede er håndteret før.</summary>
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
