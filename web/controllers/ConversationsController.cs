using Microsoft.AspNetCore.Mvc;
using web.Services.AssistantApi.Dtos.Common;
using web.Services.AssistantApi.Interfaces;
using web.ViewModels.Conversations;

namespace web.Controllers;

/// <summary>
/// Siden Samtaler (step 13): de gemte samtaler, nyeste først, med søgning i beskeder, titler og resuméer. En samtale åbnes på siden
/// Assistent (/Assistant/Index/{id}) og kan fortsættes der. Sletning sker med POST og svarer med en omdirigering (Post/Redirect/Get).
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
        var history = Value(await assistantApi.GetConversationsAsync((page - 1) * PageSize, PageSize, cancellationToken));
        // Projektets navn ved samtaler i et projekt (step 18).
        var projectNames = history.Items.Any(x => x.ProjectId is not null)
            ? Value(await assistantApi.GetProjectsAsync(cancellationToken)).ToDictionary(x => x.Id, x => x.Name)
            : [];
        return View(history.ToIndexConversationsViewModel(page, PageSize, historyOff, projectNames, message, error));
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
    /// Slet alle samtaler (step 47): knappen øverst til højre på siden. Det samme api-kald som Slet al samtalehistorik under Privatliv og data,
    /// så der er én sletning at ændre. Det, assistenten husker (Hukommelse), bliver. Spørgsmålet stilles i browseren (data-confirm).
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> DeleteAll(CancellationToken cancellationToken)
    {
        var deleted = Value(await assistantApi.DeleteAllConversationsAsync(cancellationToken)).Deleted;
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
