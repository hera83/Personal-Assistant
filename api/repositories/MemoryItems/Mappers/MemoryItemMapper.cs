using System.Linq.Expressions;
using api.Data.Models;
using api.Extensions;
using api.Repositories.MemoryItems.Dtos;

namespace api.Repositories.MemoryItems.Mappers;

public static class MemoryItemMapper
{
    public static readonly Expression<Func<MemoryItem, MemoryItemDto>> ToDtoExpression = x => new MemoryItemDto
    {
        Id = x.Id,
        Category = x.Category,
        Text = x.Text,
        Status = x.Status,
        Source = x.Source,
        SourceConversationId = x.SourceConversationId,
        CreatedAt = x.CreatedAt,
        UpdatedAt = x.UpdatedAt
    };

    private static readonly Func<MemoryItem, MemoryItemDto> CompiledToDto = ToDtoExpression.Compile();

    public static MemoryItemDto ToDto(this MemoryItem entity) => CompiledToDto(entity);

    /// <summary>Teksten, en hukommelses embedding beregnes ud fra (step 25), højst maxChars tegn.</summary>
    public static string EmbeddingText(string text, int maxChars) => text.Truncate(maxChars);

    public static MemoryItem ToEntity(this CreateMemoryItemDto dto, Guid userId) => new()
    {
        UserId = userId,
        Category = dto.Category,
        Text = dto.Text,
        Status = dto.Status,
        Source = dto.Source,
        SourceConversationId = dto.SourceConversationId
    };

    public static void ApplyTo(this UpdateMemoryItemDto dto, MemoryItem entity)
    {
        entity.Category = dto.Category;
        entity.Text = dto.Text;
    }
}
