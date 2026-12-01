using System.Linq.Expressions;
using api.Data.Models;
using api.Extensions;
using api.Repositories.Conversations.Dtos;

namespace api.Repositories.Conversations.Mappers;

public static class ConversationMapper
{
    public static readonly Expression<Func<Conversation, ConversationDto>> ToDtoExpression = x => new ConversationDto
    {
        Id = x.Id,
        Title = x.Title,
        LastMessageAt = x.LastMessageAt,
        HasExternalContent = x.HasExternalContent,
        AssistantName = x.AssistantName,
        Soul = x.Soul,
        IsTemporary = x.IsTemporary,
        Summary = x.Summary,
        CreatedAt = x.CreatedAt,
        ProjectId = x.ProjectLink != null ? x.ProjectLink.ProjectId : null
    };

    public static readonly Expression<Func<Conversation, ConversationListItemDto>> ToListItemDtoExpression = x => new ConversationListItemDto
    {
        Id = x.Id,
        Title = x.Title,
        Summary = x.Summary,
        LastMessageAt = x.LastMessageAt ?? x.CreatedAt,
        CreatedAt = x.CreatedAt,
        MessageCount = x.Messages.Count,
        ProjectId = x.ProjectLink != null ? x.ProjectLink.ProjectId : null
    };

    public static readonly Expression<Func<ConversationMessage, ConversationMessageDto>> ToMessageDtoExpression = x => new ConversationMessageDto
    {
        Id = x.Id,
        ConversationId = x.ConversationId,
        Role = x.Role,
        Content = x.Content,
        Status = x.Status,
        ModelName = x.ModelName,
        PromptTokens = x.PromptTokens,
        CompletionTokens = x.CompletionTokens,
        DurationMs = x.DurationMs,
        ToolCallsJson = x.ToolCallsJson,
        SourcesJson = x.SourcesJson,
        AttachmentsJson = x.AttachmentsJson,
        Source = x.Source,
        CreatedAt = x.CreatedAt
    };

    private static readonly Func<Conversation, ConversationDto> CompiledToDto = ToDtoExpression.Compile();
    private static readonly Func<ConversationMessage, ConversationMessageDto> CompiledToMessageDto = ToMessageDtoExpression.Compile();

    public static ConversationDto ToDto(this Conversation entity) => CompiledToDto(entity);

    /// <summary>Teksten, en samtales embedding beregnes ud fra (step 25): titlen og resuméet, højst maxChars tegn.</summary>
    public static string EmbeddingText(string title, string? summary, int maxChars) => (title + "\n\n" + summary).Truncate(maxChars);

    public static ConversationMessageDto ToDto(this ConversationMessage entity) => CompiledToMessageDto(entity);

    public static ConversationMessage ToEntity(this CreateConversationMessageDto dto, Guid userId) => new()
    {
        ConversationId = dto.ConversationId,
        UserId = userId,
        Role = dto.Role,
        Content = dto.Content,
        Status = dto.Status,
        ModelName = dto.ModelName,
        SourcesJson = dto.SourcesJson,
        AttachmentsJson = dto.AttachmentsJson,
        Source = dto.Source
    };

    public static void ApplyTo(this CompleteConversationMessageDto dto, ConversationMessage entity)
    {
        entity.Content = dto.Content;
        entity.Status = dto.Status;
        entity.PromptTokens = dto.PromptTokens;
        entity.CompletionTokens = dto.CompletionTokens;
        entity.DurationMs = dto.DurationMs;
        entity.ToolCallsJson = dto.ToolCallsJson;
    }
}
