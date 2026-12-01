using System.ComponentModel.DataAnnotations;

namespace api.Dtos.Notifications;

public class GetAllNotificationsRequestDto
{
    /// <summary>Så mange af de nyeste (1-200).</summary>
    [Range(1, 200, ErrorMessage = "Take skal være mellem 1 og 200.")]
    public int Take { get; set; } = 50;
}
