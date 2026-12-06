using Microsoft.AspNetCore.Mvc;
using web.Services.AssistantApi.Dtos.Common;
using web.Services.AssistantApi.Interfaces;
using web.ViewModels.Conversations;

namespace web.Controllers;

/// <summary>
/// Siden Samtaler (step 13): de gemte samtaler uden for projekter, nyeste først, med søgning i beskeder, titler og resuméer (også i projekterne,
/// med projektets navn, step 67). En samtale åbnes på siden Assistent (/Assistant/Index/{id}) og kan fortsættes der. Samtaler i et projekt står
/// på projektets fane Samtaler. Sletning sker med POST og svarer med en omdirigering (Post/Redirect/Get).
/// </summary>
public class ConversationsController(IAssistantApiService assistantApi) : Controller
{
    public const int PageSize = 25;
    public const int MaxSearchResults = 50;

    /// <summary>api tager højst så lange søgninger.</summary>
    private const int MaxQueryLength = 500;

    private const string MessageKey = "Conversations.Message";
    private const string ErrorKey = "Conversations.Error";

    [HttpGet]
    public async Task<IActionResult> Index(string? q, int? side, CancellationToken cancellationToken)
    {
        var settings = await assistantApi.GetSettingsAsync(cancellationToken);
        var historyOff = settings.IsSuccess && settings.Value?.SaveConversationHistory == false;
        var message = TempData[MessageKey] as string;
        var error = TempData[ErrorKey] as string;

        var query = q?.Trim();
        if (!string.IsNullOrEmpty(query))
        {
            query = query.Length > MaxQueryLength ? query[..MaxQueryLength] : query;
            var hits = Value(await assistantApi.SearchConversationsAsync(query, MaxSearchResults, cancellationToken));
            return View(hits.ToIndexConversationsViewModel(query, historyOff, message, error));
        }

        var page = Math.Max(1, side ?? 1);
        // Kun samtaler uden for projekter (step 67). Projektets samtaler står på projektets fane Samtaler.
        var history = Value(await assistantApi.GetConversationsAsync((page - 1) * PageSize, PageSize, cancellationToken: cancellationToken));
        return View(history.ToIndexConversationsViewModel(page, PageSize, historyOff, message, error));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(Guid id, string? q, int? side, CancellationToken cancellationToken)
    {
        var result = await assistantApi.DeleteConversationAsync(id, cancellationToken);
        if (result.Outcome == ApiOutcome.NotFound)
        {
            TempData[ErrorKey] = "Samtalen findes ikke længere.";
        }
        else
        {
            Value(result);
            TempData[MessageKey] = "Samtalen er slettet.";
        }

        return RedirectToAction(nameof(Index), new { q = string.IsNullOrWhiteSpace(q) ? null : q, side = side > 1 ? side : null });
    }

    /// <summary>
    /// Slet alle samtaler (step 47): knappen øverst til højre på siden. Sletter kun de samtaler, siden viser, og ikke samtalerne i projekter (step 67).
    /// Slet al samtalehistorik under Privatliv og data sletter alt. Det, assistenten husker (Hukommelse), bliver. Spørgsmålet stilles i browseren
    /// (data-confirm).
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> DeleteAll(CancellationToken cancellationToken)
    {
        var deleted = Value(await assistantApi.DeleteAllConversationsAsync(outsideProjects: true, cancellationToken)).Deleted;
        TempData[MessageKey] = deleted switch
        {
            0 => "Der var ingen samtaler at slette.",
            1 => "Alle samtaler er slettet (1 samtale).",
            _ => $"Alle samtaler er slettet ({deleted} samtaler)."
        };

        return RedirectToAction(nameof(Index));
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
