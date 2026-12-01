using web.Repositories.Users.Dtos;
using web.Services.AssistantApi.Dtos.Mailbox;

namespace web.Managers.Mailbox.Dtos;

/// <summary>Fanen Postkasse: postkassen fra api (eller null) og brugerne, der kan være ejer.</summary>
public class MailboxSettingsDto
{
    public MailboxDto? Mailbox { get; set; }
    public List<UserDto> Users { get; set; } = [];
}
