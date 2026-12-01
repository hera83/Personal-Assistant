namespace web.Services.AssistantApi.Dtos.Me;

public class GetMeResponseDto
{
    public Guid UserId { get; set; }
    public bool IsAdmin { get; set; }
}
