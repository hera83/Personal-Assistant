using System.Text.Json;
using api.Repositories.Conversations.Dtos;

namespace api.Dtos.Conversations;

public static class ConversationsMapper
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static GetByIdConversationsResponseDto ToGetByIdConversationsResponseDto(this ConversationDto conversation, List<ConversationMessageDto> messages) => new()
    {
        Id = conversation.Id,
        Title = conversation.Title,
        CreatedAt = conversation.CreatedAt,
        LastMessageAt = conversation.LastMessageAt,
        ProjectId = conversation.ProjectId,
        Messages = messages.Select(x => new ConversationMessageItemDto
        {
            Id = x.Id,
            Role = x.Role,
            Content = x.Content,
            Status = x.Status.ToString(),
            Model = x.ModelName,
            CreatedAt = x.CreatedAt,
            ToolCalls = string.IsNullOrEmpty(x.ToolCallsJson) ? [] : JsonSerializer.Deserialize<List<ConversationToolCallItemDto>>(x.ToolCallsJson, Json) ?? [],
            Sources = string.IsNullOrEmpty(x.SourcesJson) ? [] : JsonSerializer.Deserialize<List<ConversationSourceItemDto>>(x.SourcesJson, Json) ?? [],
            Attachments = string.IsNullOrEmpty(x.AttachmentsJson) ? [] : JsonSerializer.Deserialize<List<ConversationAttachmentItemDto>>(x.AttachmentsJson, Json) ?? [],
            Source = x.Source
        }).ToList()
    };

    public static GetAllConversationsResponseDto ToGetAllConversationsResponseDto(this ConversationHistoryDto history, int skip, int take) => new()
    {
        Items = history.Items.Select(x => new ConversationHistoryItemDto
        {
            Id = x.Id,
            Title = x.Title,
            Summary = x.Summary,
            LastMessageAt = x.LastMessageAt,
            CreatedAt = x.CreatedAt,
            MessageCount = x.MessageCount,
            ProjectId = x.ProjectId
        }).ToList(),
        TotalCount = history.TotalCount,
        Skip = skip,
        Take = take
    };

    public static SearchConversationsResponseDto ToSearchConversationsResponseDto(this List<ConversationHitDto> hits) => new()
    {
        Hits = hits.Select(x => new ConversationHitItemDto
        {
            Id = x.Id,
            Title = x.Title,
            Summary = x.Summary,
            LastMessageAt = x.LastMessageAt,
            Excerpt = x.Excerpt,
            ProjectId = x.ProjectId,
            ProjectName = x.ProjectName
        }).ToList()
    };

    public static DeleteAllConversationsResponseDto ToDeleteAllConversationsResponseDto(int deleted) => new() { Deleted = deleted };
}
