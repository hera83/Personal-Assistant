using api.Dtos.ReadAloud;
using api.Extensions;
using api.Infrastructure.Authentication;
using api.Managers.ReadAloud.Dtos;
using api.Managers.ReadAloud.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace api.Controllers;

/// <summary>
/// Prøv oplæsningen (step 58): en tekst, som den læses op, og som lyd med brugerens stemme, hastighed og forkortelser. Selve oplæsningen
/// af dokumenter kører over realtidskanalen (step 56). Bruger-ejede.
/// </summary>
[ApiController]
[Route("[controller]/[action]")]
[Authorize(Policy = AuthorizationPolicies.UserContext)]
public class ReadAloudController(IReadAloudManager readAloudManager) : ControllerBase
{
    /// <summary>Teksten delt i sætninger, som den står, og som stemmen siger den.</summary>
    [HttpPost]
    public async Task<ActionResult<PreviewReadAloudResponseDto>> Preview(PreviewReadAloudRequestDto request, CancellationToken cancellationToken) =>
        Ok((await readAloudManager.PreviewAsync(UserContext.RequireUserId(User), request.Text, cancellationToken)).ToPreviewReadAloudResponseDto());

    /// <summary>Teksten som WAV. 400, når der intet er at læse op, og 409, når rollen Tale ud ikke er sat, eller dens server er slået fra.</summary>
    [HttpPost]
    [ProducesResponseType<FileContentResult>(StatusCodes.Status200OK, "audio/wav")]
    public async Task<IActionResult> Speak(SpeakReadAloudRequestDto request, CancellationToken cancellationToken)
    {
        var result = await readAloudManager.SpeakAsync(UserContext.RequireUserId(User), request.Text, cancellationToken);
        return result.Outcome switch
        {
            ReadAloudOutcome.Success => File(PcmAudioHelper.ToWav(result.Pcm16, result.SampleRate), "audio/wav"),
            ReadAloudOutcome.NoSpeechOut => Problem(statusCode: StatusCodes.Status409Conflict,
                detail: "Teksten kan ikke læses op, fordi rollen Tale ud ikke er sat, eller dens server er slået fra. En administrator kan sætte den under Indstillinger."),
            _ => Problem(statusCode: StatusCodes.Status400BadRequest, detail: "Der er ingen tekst at læse op.")
        };
    }
}
