using web.Infrastructure.Authentication;
using web.Services.AssistantApi.Dtos.Common;
using web.Services.AssistantApi.Dtos.Conversations;
using web.Services.AssistantApi.Interfaces;
using web.ViewModels.Assistant;
using Microsoft.AspNetCore.Mvc;

namespace web.Controllers;

/// <summary>
/// Siden Assistent (forsiden): samtalen med assistenten. Beskederne sendes og streames på realtidskanalen af js/assistant.js.
/// Siden viser den samtale, cookien peger på, så samtalen bliver stående, når brugeren går til en anden side og tilbage. En samtale fra
/// siden Samtaler åbnes med /Assistant/Index/{id}. En ny samtale i et projekt startes fra projektsiden med /Assistant?projectId=… (step 18), og
/// en samtale i et projekt viser projektet øverst.
/// </summary>
public class AssistantController(IAssistantApiService assistantApi) : Controller
{
    /// <summary>Samtalen, siden viser. Sættes af js/assistant.js, slettes af Ny samtale og forsvinder, når browseren lukkes.</summary>
    public const string ConversationCookie = "web.conversation";

    /// <summary>Siden med samtalen fra cookien, eller med id samtalen fra siden Samtaler, som js/assistant.js så husker i cookien.</summary>
    [HttpGet]
    public async Task<IActionResult> Index(Guid? id, Guid? projectId, CancellationToken cancellationToken)
    {
        var status = await assistantApi.GetStatusAsync(cancellationToken);
        ConversationDto? conversation = null;
        Guid conversationId = default;
        var connected = status.State == ApiConnectionState.Connected;
        var newInProject = connected && id is null && projectId is not null;
        if (connected && !newInProject && (id is not null || Guid.TryParse(Request.Cookies[ConversationCookie], out conversationId)))
        {
            conversationId = id ?? conversationId;
            // En samtale, der ikke findes (slettet eller en anden brugers), giver bare en ny samtale.
            var result = await assistantApi.GetConversationAsync(conversationId, cancellationToken);
            conversation = result.IsSuccess ? result.Value : null;
        }

        var model = status.ToIndexAssistantViewModel(conversation, User.IsInRole(UserClaimTypes.AdminRole), ConversationCookie);

        // Projektet, en ny samtale startes i, eller som samtalen hører til. Et projekt, der ikke findes, giver bare en samtale uden projekt.
        if ((newInProject ? projectId : conversation?.ProjectId) is { } shownProjectId)
        {
            var project = await assistantApi.GetProjectAsync(shownProjectId, cancellationToken);
            if (project.IsSuccess && project.Value is not null)
            {
                model.WithProject(project.Value, startsInProject: conversation is null);
            }
        }

        return View(model);
    }
}
