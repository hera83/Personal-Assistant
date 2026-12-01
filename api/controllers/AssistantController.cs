using api.Dtos.Assistant;
using api.Infrastructure.Authentication;
using api.Managers.Conversations.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace api.Controllers;

/// <summary>Assistentens status til statusfeltet og siden Assistent i web og eksemplet på systembeskeden til Indstillinger.</summary>
[ApiController]
[Route("[controller]/[action]")]
[Authorize(Policy = AuthorizationPolicies.UserContext)]
public class AssistantController(IConversationManager conversationManager) : ControllerBase
{
    /// <summary>
    /// Assistentens navn og billede og brugerens tema, modellen til rollen Samtale og status for serveren bag den.
    /// Statusjobbets besked får kun administratorer.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<GetStatusAssistantResponseDto>> GetStatus(CancellationToken cancellationToken)
    {
        var status = await conversationManager.GetStatusAsync(UserContext.RequireUserId(User), cancellationToken);
        return Ok(status.ToGetStatusAssistantResponseDto(includeDetails: UserContext.IsAdmin(User)));
    }

    /// <summary>Eksempel på prompt: systembeskeden, som en ny samtale ville starte med, bygget med navnet og Soul'en i forespørgslen.</summary>
    [HttpPost]
    public async Task<ActionResult<PreviewPromptAssistantResponseDto>> PreviewPrompt(PreviewPromptAssistantRequestDto request, CancellationToken cancellationToken)
    {
        var prompt = await conversationManager.PreviewSystemPromptAsync(UserContext.RequireUserId(User), request.AssistantName, request.Soul, cancellationToken);
        return Ok(AssistantMapper.ToPreviewPromptAssistantResponseDto(prompt));
    }
}
