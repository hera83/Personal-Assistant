using api.Data.Models;
using api.Managers.Memories.Dtos;
using api.Repositories.MemoryItems.Dtos;

namespace api.Dtos.Memory;

public static class MemoryMapper
{
    public static GetAllMemoryResponseDto ToGetAllMemoryResponseDto(this MemoryOverviewDto overview) => new()
    {
        LearningAndMemory = overview.LearningAndMemory,
        Items = overview.Items.Select(x => x.Fill(new MemoryEntryDto())).ToList()
    };

    public static SaveMemoryDto ToSaveMemoryDto(this CreateMemoryRequestDto request) => new()
    {
        Category = Enum.Parse<MemoryCategory>(request.Category),
        Text = request.Text
    };

    public static SaveMemoryDto ToSaveMemoryDto(this UpdateMemoryRequestDto request) => new()
    {
        Category = Enum.Parse<MemoryCategory>(request.Category),
        Text = request.Text
    };

    public static CreateMemoryResponseDto ToCreateMemoryResponseDto(this MemoryItemDto item) => item.Fill(new CreateMemoryResponseDto());

    public static UpdateMemoryResponseDto ToUpdateMemoryResponseDto(this MemoryItemDto item) => item.Fill(new UpdateMemoryResponseDto());

    public static ApproveMemoryResponseDto ToApproveMemoryResponseDto(this MemoryItemDto item) => item.Fill(new ApproveMemoryResponseDto());

    public static DeleteAllMemoryResponseDto ToDeleteAllMemoryResponseDto(int deleted) => new() { Deleted = deleted };

    private static T Fill<T>(this MemoryItemDto item, T dto) where T : MemoryEntryDto
    {
        dto.Id = item.Id;
        dto.Category = item.Category.ToString();
        dto.Text = item.Text;
        dto.Status = item.Status.ToString();
        dto.Source = item.Source.ToString();
        dto.SourceConversationId = item.SourceConversationId;
        dto.CreatedAt = item.CreatedAt;
        dto.UpdatedAt = item.UpdatedAt;
        return dto;
    }
}
