using api.Managers.Notifications.Dtos;

namespace api.Managers.Notifications.Interfaces;

public interface INotificationManager
{
    /// <summary>
    /// Jobbet: påmindelser, der skal komme nu, og opgaver med frist i morgen (fra kl. 8 i dansk tid) bliver til notifikationer, notifikationer
    /// til alle administratorer deles ud, og nye notifikationer sendes som push efter brugerens indstillinger. Giver det, jobbet sender på
    /// realtidskanalen.
    /// </summary>
    Task<NotificationRunDto> ProcessAsync(CancellationToken cancellationToken = default);

    /// <summary>Jobbet: sletter notifikationer og færdige påmindelser, der er ældre end Notifications:RetentionDays.</summary>
    Task<int> CleanupAsync(CancellationToken cancellationToken = default);

    /// <summary>Send test: en push til alle brugerens enheder uden om indstillingerne. Udløbne abonnementer slettes.</summary>
    Task<SendTestResultDto> SendTestAsync(Guid userId, CancellationToken cancellationToken = default);
}
