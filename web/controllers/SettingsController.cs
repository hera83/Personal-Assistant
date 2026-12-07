using Microsoft.AspNetCore.Mvc;
using web.Extensions;
using web.Services.AssistantApi.Dtos.Common;
using web.Services.AssistantApi.Dtos.Settings;
using web.Services.AssistantApi.Interfaces;
using web.ViewModels.Settings;

namespace web.Controllers;

/// <summary>
/// Indstillinger: fanerne Generelt (navn, aktiveringsord, stemme, talehastighed, billede og tema), Soul / personlighed, Privatliv og data
/// og Enheder og tilladelser. Indstillingerne gælder den indloggede bruger på alle enheder og gemmes i api. Hver fane gemmer sine egne felter
/// og sender resten uændret. Enheder og tilladelser gælder kun enheden og gemmes i browseren (js/devices.js).
/// </summary>
public class SettingsController(IAssistantApiService assistantApi) : Controller
{
    private const string MessageKey = "Settings.Message";
    private const string ErrorKey = "Settings.Error";

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) =>
        View((await GetSettingsAsync(cancellationToken)).ToIndexSettingsViewModel(TempData[MessageKey] as string, TempData[ErrorKey] as string));

    [HttpPost]
    public async Task<IActionResult> Index(IndexSettingsViewModel model, CancellationToken cancellationToken)
    {
        var current = await GetSettingsAsync(cancellationToken);
        if (ModelState.IsValid)
        {
            var result = await assistantApi.UpdateSettingsAsync(model.ToUpdateSettingsRequestDto(current), cancellationToken);
            if (result.IsSuccess)
            {
                TempData[MessageKey] = "Indstillingerne er gemt.";
                return RedirectToAction(nameof(Index));
            }

            AddErrors(result, nameof(model.AssistantName), nameof(model.WakeWord), nameof(model.Voice), nameof(model.Theme));
        }

        model.Refill(current);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Soul(CancellationToken cancellationToken) =>
        View((await GetSettingsAsync(cancellationToken)).ToSoulSettingsViewModel(TempData[MessageKey] as string));

    /// <summary>Gemmer Soul'en. Command=preview viser eksemplet på prompt, og Command=default indsætter standarden. Ingen af dem gemmer.</summary>
    [HttpPost]
    public async Task<IActionResult> Soul(SoulSettingsViewModel model, CancellationToken cancellationToken)
    {
        var current = await GetSettingsAsync(cancellationToken);
        model.Refill(current);
        if (model.Command == "default")
        {
            ModelState.Remove(nameof(model.Soul));
            model.Soul = current.DefaultSoul;
            model.Message = "Standarden er sat ind. Klik på Gem indstillinger for at bruge den.";
            return View(model);
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        if (model.Command == "preview")
        {
            var preview = await assistantApi.PreviewPromptAsync(SettingsViewModelMapper.ToPreviewPromptRequestDto(current.AssistantName, model.Soul), cancellationToken);
            model.PromptPreview = Value(preview).Prompt;
            return View(model);
        }

        var result = await assistantApi.UpdateSettingsAsync(model.ToUpdateSettingsRequestDto(current), cancellationToken);
        if (!result.IsSuccess)
        {
            AddErrors(result, nameof(model.Soul));
            return View(model);
        }

        TempData[MessageKey] = "Soul'en er gemt. Den gælder fra næste nye samtale.";
        return RedirectToAction(nameof(Soul));
    }

    [HttpGet]
    public async Task<IActionResult> Privacy(CancellationToken cancellationToken) =>
        View((await GetSettingsAsync(cancellationToken)).ToPrivacySettingsViewModel(TempData[MessageKey] as string));

    [HttpPost]
    public async Task<IActionResult> Privacy(PrivacySettingsViewModel model, CancellationToken cancellationToken)
    {
        var current = await GetSettingsAsync(cancellationToken);
        var result = await assistantApi.UpdateSettingsAsync(model.ToUpdateSettingsRequestDto(current), cancellationToken);
        if (!result.IsSuccess)
        {
            AddErrors(result);
            model.Refill(current);
            return View(model);
        }

        TempData[MessageKey] = "Privatlivsvalgene er gemt.";
        return RedirectToAction(nameof(Privacy));
    }

    /// <summary>Slet al samtalehistorik (step 13). Det, assistenten husker, bliver.</summary>
    [HttpPost]
    public async Task<IActionResult> DeleteHistory(CancellationToken cancellationToken)
    {
        var deleted = Value(await assistantApi.DeleteAllConversationsAsync(cancellationToken: cancellationToken)).Deleted;
        TempData[MessageKey] = deleted == 1 ? "Al samtalehistorik er slettet (1 samtale)." : $"Al samtalehistorik er slettet ({deleted} samtaler).";
        return RedirectToAction(nameof(Privacy));
    }

    /// <summary>Slet al hukommelse og alle forslag (step 13). Samtalerne bliver.</summary>
    [HttpPost]
    public async Task<IActionResult> DeleteMemory(CancellationToken cancellationToken)
    {
        var deleted = Value(await assistantApi.DeleteAllMemoryAsync(cancellationToken)).Deleted;
        TempData[MessageKey] = deleted == 1 ? "Al hukommelse er slettet (1 oplysning)." : $"Al hukommelse er slettet ({deleted} oplysninger).";
        return RedirectToAction(nameof(Privacy));
    }

    /// <summary>Slet personregistret (step 74): alle personer med oplysninger og relationer. Hukommelsesregistret og samtalerne bliver.</summary>
    [HttpPost]
    public async Task<IActionResult> DeletePeople(CancellationToken cancellationToken)
    {
        var deleted = Value(await assistantApi.DeleteAllPeopleAsync(cancellationToken)).Deleted;
        TempData[MessageKey] = deleted == 1 ? "Personregistret er slettet (1 person)." : $"Personregistret er slettet ({deleted} personer).";
        return RedirectToAction(nameof(Privacy));
    }

    /// <summary>Enheder og tilladelser: mikrofonen og oplæsningen på denne enhed. Valgene gemmes i browseren, så siden har ingen data.</summary>
    [HttpGet]
    public IActionResult Devices() => View();

    /// <summary>Uploader assistentens billede. Størrelse og endelse tjekkes her for en hurtig besked, indholdet i api.</summary>
    [HttpPost]
    [RequestSizeLimit(SettingsViewModelMapper.MaxAvatarBytes + 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = SettingsViewModelMapper.MaxAvatarBytes + 1024 * 1024)]
    public async Task<IActionResult> UploadAvatar(IFormFile? avatar, CancellationToken cancellationToken)
    {
        var extension = Path.GetExtension(avatar?.FileName ?? string.Empty).ToLowerInvariant();
        if (avatar is null || avatar.Length == 0)
        {
            TempData[ErrorKey] = "Vælg et billede.";
        }
        else if (avatar.Length > SettingsViewModelMapper.MaxAvatarBytes)
        {
            TempData[ErrorKey] = "Billedet må højst være 2 MB.";
        }
        else if (!SettingsViewModelMapper.AvatarExtensions.Contains(extension))
        {
            TempData[ErrorKey] = "Billedet skal være PNG, JPEG eller WebP.";
        }
        else
        {
            await using var content = avatar.OpenReadStream();
            var result = await assistantApi.UploadAvatarAsync(content, avatar.FileName, avatar.ContentType, cancellationToken);
            if (result.IsSuccess)
            {
                TempData[MessageKey] = "Billedet er gemt.";
            }
            else
            {
                TempData[ErrorKey] = result.Outcome == ApiOutcome.BadRequest ? string.Join(" ", result.Errors.SelectMany(x => x.Value)) : result.Message;
            }
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> DeleteAvatar(CancellationToken cancellationToken)
    {
        var result = await assistantApi.DeleteAvatarAsync(cancellationToken);
        TempData[MessageKey] = result.Outcome == ApiOutcome.NotFound ? "Der var intet billede." : "Billedet er fjernet.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Billedet til sidebaren og samtalen. Adressen har versionen (v), så browseren må gemme det, til der kommer et nyt.</summary>
    [HttpGet]
    public async Task<IActionResult> Avatar(string? v, CancellationToken cancellationToken)
    {
        var result = await assistantApi.GetAvatarAsync(cancellationToken);
        if (result.Outcome == ApiOutcome.NotFound)
        {
            return NotFound();
        }

        var image = Value(result);
        Response.Headers.CacheControl = string.IsNullOrEmpty(v) ? "private, no-cache" : "private, max-age=31536000, immutable";
        Response.Headers.XContentTypeOptions = "nosniff";
        return File(image.Content, image.ContentType);
    }

    /// <summary>Eksempel på prompt til js/settings.js: systembeskeden med det gemte navn og Soul'en i editoren.</summary>
    [HttpPost]
    public async Task<IActionResult> PromptPreview([FromBody] PromptPreviewSettingsViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return Json(SettingsViewModelMapper.ToPromptPreviewResultSettingsViewModel(null, "Soul'en må højst være 8000 tegn."));
        }

        var current = await GetSettingsAsync(cancellationToken);
        var preview = await assistantApi.PreviewPromptAsync(SettingsViewModelMapper.ToPreviewPromptRequestDto(current.AssistantName, model.Soul), cancellationToken);
        return Json(preview.IsSuccess
            ? SettingsViewModelMapper.ToPromptPreviewResultSettingsViewModel(preview.Value?.Prompt, null)
            : SettingsViewModelMapper.ToPromptPreviewResultSettingsViewModel(null, preview.Message ?? "Eksemplet kunne ikke laves."));
    }

    private async Task<SettingsDto> GetSettingsAsync(CancellationToken cancellationToken) =>
        Value(await assistantApi.GetSettingsAsync(cancellationToken));

    private void AddErrors(ApiResult result, params string[] fields)
    {
        if (result.Outcome != ApiOutcome.BadRequest)
        {
            Value(result);
        }

        ModelState.AddErrors(result.Errors, fields);
    }

    private static T Value<T>(ApiResult<T> result) =>
        result.IsSuccess && result.Value is not null ? result.Value : throw new InvalidOperationException($"Uventet svar fra api: {result.Outcome}. {result.Message}");

    private static void Value(ApiResult result)
    {
        if (!result.IsSuccess)
        {
            throw new InvalidOperationException($"Uventet svar fra api: {result.Outcome}. {result.Message}");
        }
    }
}
