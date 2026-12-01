using api.Dtos.Settings;
using api.Infrastructure.Authentication;
using api.Infrastructure.Logging;
using api.Managers.Settings;
using api.Managers.Settings.Dtos;
using api.Managers.Settings.Interfaces;
using api.Repositories.Avatars.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace api.Controllers;

/// <summary>
/// Brugerens indstillinger og assistentens billede (siden Indstillinger i web). Alt gælder den bruger, kaldet sker på vegne af.
/// Visning og sletning af billedet bruger kun IAvatarRepository og kalder det direkte (hybrid-reglen i managers.md).
/// </summary>
[ApiController]
[Route("[controller]/[action]")]
[Authorize(Policy = AuthorizationPolicies.UserContext)]
public class SettingsController(ISettingsManager settingsManager, IAvatarRepository avatarRepository, ILogger<SettingsController> logger) : ControllerBase
{
    /// <summary>Plads til billedet og formularens øvrige felter.</summary>
    private const long MaxUploadRequestBytes = SettingsManager.MaxAvatarBytes + 1024 * 1024;

    /// <summary>Brugerens indstillinger, eller standardindstillingerne (updatedAt er null), og assistentens billede.</summary>
    [HttpGet]
    public async Task<ActionResult<GetSettingsResponseDto>> Get(CancellationToken cancellationToken) =>
        Ok((await settingsManager.GetAsync(UserContext.RequireUserId(User), cancellationToken)).ToGetSettingsResponseDto());

    /// <summary>Gemmer alle indstillingerne. Navn og Soul gælder fra næste nye samtale.</summary>
    [HttpPut]
    public async Task<ActionResult<UpdateSettingsResponseDto>> Update(UpdateSettingsRequestDto request, CancellationToken cancellationToken)
    {
        var userId = UserContext.RequireUserId(User);
        var settings = await settingsManager.SaveAsync(userId, request.ToSaveUserSettingDto(), cancellationToken);
        logger.LogAudit("UpdateSettings", $"User:{userId}", UserContext.Describe(User));
        return Ok(settings.ToUpdateSettingsResponseDto());
    }

    /// <summary>Uploader assistentens billede (feltet file): PNG, JPEG eller WebP på højst 2 MB. Erstatter et tidligere billede.</summary>
    [HttpPost]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxUploadRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxUploadRequestBytes)]
    public async Task<ActionResult<UploadAvatarSettingsResponseDto>> UploadAvatar(IFormFile? file, CancellationToken cancellationToken)
    {
        var userId = UserContext.RequireUserId(User);
        SetAvatarResultDto result;
        if (file is null)
        {
            result = new SetAvatarResultDto { Outcome = SetAvatarOutcome.Empty };
        }
        else
        {
            await using var content = file.OpenReadStream();
            result = await settingsManager.SetAvatarAsync(userId, new UploadAvatarDto { Content = content, FileName = file.FileName, Length = file.Length }, cancellationToken);
        }

        if (result.Outcome != SetAvatarOutcome.Success)
        {
            ModelState.AddModelError(nameof(file), result.Outcome switch
            {
                SetAvatarOutcome.TooLarge => "Billedet må højst være 2 MB.",
                SetAvatarOutcome.InvalidType => "Billedet skal være PNG, JPEG eller WebP.",
                _ => "Vælg et billede."
            });
            return ValidationProblem(ModelState);
        }

        logger.LogAudit("UpdateAvatar", $"User:{userId}", UserContext.Describe(User));
        return Ok(result.Avatar!.ToUploadAvatarSettingsResponseDto());
    }

    /// <summary>Assistentens billede som fil, eller 404, når brugeren ikke har et.</summary>
    [HttpGet]
    public async Task<IActionResult> GetAvatar(CancellationToken cancellationToken)
    {
        var file = await avatarRepository.GetFileAsync(UserContext.RequireUserId(User), cancellationToken);
        return file is null ? NotFound() : PhysicalFile(file.AbsolutePath, file.ContentType);
    }

    /// <summary>Sletter assistentens billede, så standardikonet bruges igen.</summary>
    [HttpDelete]
    public async Task<IActionResult> DeleteAvatar(CancellationToken cancellationToken)
    {
        var userId = UserContext.RequireUserId(User);
        if (!await avatarRepository.DeleteAsync(userId, cancellationToken))
        {
            return NotFound();
        }

        logger.LogAudit("DeleteAvatar", $"User:{userId}", UserContext.Describe(User));
        return NoContent();
    }
}
