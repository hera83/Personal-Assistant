using web.Extensions;
using web.Services.AssistantApi.Dtos.Conversations;

namespace web.ViewModels.Conversations;

public static class ConversationsViewModelMapper
{
    public static IndexConversationsViewModel ToIndexConversationsViewModel(this ConversationHistoryDto history, int page, int pageSize, bool historyOff,
        IReadOnlyDictionary<Guid, string> projectNames, string? message, string? error) => new()
    {
        HistoryOff = historyOff,
        Items = history.Items.Select(x => new ConversationItemViewModel
        {
            Id = x.Id,
            Title = x.Title,
            Text = x.Summary,
            LastMessageText = x.LastMessageAt.ToLocalDisplay(),
            MessageCountText = x.MessageCount == 1 ? "1 besked" : $"{x.MessageCount} beskeder",
            ProjectName = x.ProjectId is { } projectId && projectNames.TryGetValue(projectId, out var name) ? name : null
        }).ToList(),
        TotalCount = history.TotalCount,
        Page = page,
        PageCount = Math.Max(1, (history.TotalCount + pageSize - 1) / pageSize),
        Message = message,
        Error = error
    };

    public static IndexConversationsViewModel ToIndexConversationsViewModel(this ConversationSearchDto search, string query, bool historyOff,
        string? message, string? error) => new()
    {
        Query = query,
        HistoryOff = historyOff,
        Items = search.Hits.Select(x => new ConversationItemViewModel
        {
            Id = x.Id,
            Title = x.Title,
            Text = x.Excerpt ?? x.Summary,
            LastMessageText = x.LastMessageAt.ToLocalDisplay()
        }).ToList(),
        TotalCount = search.Hits.Count,
        Message = message,
        Error = error
    };
}
