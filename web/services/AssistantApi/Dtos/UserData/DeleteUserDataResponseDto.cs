namespace web.Services.AssistantApi.Dtos.UserData;

public class DeleteUserDataResponseDto
{
    public Guid UserId { get; set; }
    public Dictionary<string, int> Deleted { get; set; } = [];
}
