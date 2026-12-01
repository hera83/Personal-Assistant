namespace web.Services.AssistantApi.Dtos.Notifications;

public class SendTestPushResultDto
{
    public int Devices { get; set; }
    public int Sent { get; set; }
    public int Expired { get; set; }
    public int Failed { get; set; }
    public List<string> Errors { get; set; } = [];
}
