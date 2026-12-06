using api.Dtos.Conversations;
using api.Infrastructure.Authentication;
using api.Infrastructure.Logging;
using api.Repositories.Conversations;
using api.Repositories.Conversations.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace api.Controllers;

/// <summary>
/// Brugerens samtaler: historikken, søgning, visning og sletning (siden Samtaler i web). Beskeder sendes og streames på realtidskanalen
/// (user_message). Midlertidige samtaler (Gem samtalehistorik slået fra) vises og findes ikke. Sletninger står i adgangsloggen.
/// </summary>
[ApiController]
[Route("[controller]/[action]")]
[Authorize(Policy = AuthorizationPolicies.UserContext)]
public class ConversationsController(IConversationRepository conversationRepository, ILogger<ConversationsController> logger) : ControllerBase
{
    /// <summary>Historikken, nyeste først, med resuméer, når de er lavet. Samtaler i projekter kun med includeProjects (step 67).</summary>
    [HttpGet]
    public async Task<ActionResult<GetAllConversationsResponseDto>> GetAll([FromQuery] GetAllConversationsRequestDto request, CancellationToken cancellationToken)
    {
        var take = Math.Min(request.Take, ConversationRepository.MaxPageSize);
        var history = await conversationRepository.GetHistoryAsync(UserContext.RequireUserId(User), request.Skip, take, request.IncludeProjects, cancellationToken);
        return Ok(history.ToGetAllConversationsResponseDto(request.Skip, take));
    }

    /// <summary>Samtaler, hvor beskederne, titlen eller resuméet passer til søgningen, bedste først, også samtaler i projekter med projektets navn.</summary>
    [HttpGet]
    public async Task<ActionResult<SearchConversationsResponseDto>> Search([FromQuery] SearchConversationsRequestDto request, CancellationToken cancellationToken) =>
        Ok((await conversationRepository.SearchAsync(UserContext.RequireUserId(User), request.Query, request.Take, cancellationToken: cancellationToken))
            .ToSearchConversationsResponseDto());

    /// <summary>En af brugerens samtaler med alle beskeder. 404, hvis den ikke findes eller tilhører en anden bruger.</summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<GetByIdConversationsResponseDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var userId = UserContext.RequireUserId(User);
        var conversation = await conversationRepository.GetByIdAsync(userId, id, cancellationToken);
        if (conversation is null)
        {
            return NotFound();
        }

        var messages = await conversationRepository.GetMessagesAsync(userId, id, cancellationToken);
        return Ok(conversation.ToGetByIdConversationsResponseDto(messages));
    }

    /// <summary>Sletter en samtale med alle beskeder og dens rækker i søgeindeksene. Hukommelse fra samtalen bliver, men mister kilden.</summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        if (!await conversationRepository.DeleteAsync(UserContext.RequireUserId(User), id, cancellationToken))
        {
            return NotFound();
        }

        logger.LogAudit("DeleteConversation", $"Conversation:{id}", UserContext.Describe(User));
        return NoContent();
    }

    /// <summary>
    /// Sletter al brugerens samtalehistorik, også midlertidige samtaler (Indstillinger → Privatliv og data). Med outsideProjects kun samtalerne uden
    /// for projekter (Slet alle på siden Samtaler, step 67).
    /// </summary>
    [HttpDelete]
    public async Task<ActionResult<DeleteAllConversationsResponseDto>> DeleteAll([FromQuery] DeleteAllConversationsRequestDto request,
        CancellationToken cancellationToken)
    {
        var userId = UserContext.RequireUserId(User);
        var deleted = request.OutsideProjects
            ? await conversationRepository.DeleteAllOutsideProjectsAsync(userId, cancellationToken)
            : await conversationRepository.DeleteAllForUserAsync(userId, cancellationToken);
        logger.LogAudit(request.OutsideProjects ? "DeleteConversationsOutsideProjects" : "DeleteAllConversations", $"User:{userId}", UserContext.Describe(User));
        return Ok(ConversationsMapper.ToDeleteAllConversationsResponseDto(deleted));
    }
}
