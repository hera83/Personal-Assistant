namespace web.Services.AssistantApi.Dtos.Memory;

public class UpdateMemoryRequestDto
{
    public string Category { get; set; } = MemoryCategories.Other;
    public string Text { get; set; } = string.Empty;
}
