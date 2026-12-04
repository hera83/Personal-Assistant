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
/// Ny samtale (step 45) spørger, om samtalen skal gemmes eller slettes: Discard sletter den (JSON til js/assistant.js), og gemmer brugeren den, sker der
/// intet, for samtalen ligger allerede i historikken.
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

        // Uden Gem samtalehistorik er samtalen midlertidig og slettes af sig selv, så Ny samtale spørger ikke (step 45). Kan indstillingerne ikke
        // hentes, spørger siden for en sikkerheds skyld.
        var settings = connected ? await assistantApi.GetSettingsAsync(cancellationToken) : null;
        var saveHistory = settings is not { IsSuccess: true, Value.SaveConversationHistory: false };

        // Filtyperne, api kan lave til Markdown, til filvælgeren under + (step 54).
        var uploadTypes = connected ? await assistantApi.GetDocumentUploadTypesAsync(cancellationToken) : null;

        var model = status.ToIndexAssistantViewModel(conversation, User.IsInRole(UserClaimTypes.AdminRole), ConversationCookie, saveHistory,
            uploadTypes is { IsSuccess: true } ? uploadTypes.Value : null);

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

    /// <summary>
    /// Sletter samtalen for altid (Slet samtalen i vinduet under Ny samtale). JSON til js/assistant.js. En samtale, der allerede er væk, tæller som
    /// slettet. Fejler sletningen, er samtalen uændret, og svaret har en besked til vinduet.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Discard(Guid id, CancellationToken cancellationToken)
    {
        var result = await assistantApi.DeleteConversationAsync(id, cancellationToken);
        if (result.IsSuccess || result.Outcome == ApiOutcome.NotFound)
        {
            return Json(new DiscardAssistantViewModel { Ok = true });
        }

        Response.StatusCode = StatusCodes.Status502BadGateway;
        return Json(new DiscardAssistantViewModel { Ok = false, Error = "Samtalen kunne ikke slettes. Prøv igen om lidt." });
    }
}
