using api.Managers.UserData.Dtos;
using api.Managers.UserData.Interfaces;
using api.Repositories.Avatars.Interfaces;
using api.Repositories.CalendarEvents.Interfaces;
using api.Repositories.Conversations.Interfaces;
using api.Repositories.Deliverables.Interfaces;
using api.Repositories.DocumentFiles.Interfaces;
using api.Repositories.DocumentFolders.Interfaces;
using api.Repositories.KnownUsers.Interfaces;
using api.Repositories.Mailboxes.Interfaces;
using api.Repositories.MailMessages.Interfaces;
using api.Repositories.MeetingReports.Interfaces;
using api.Repositories.Meetings.Interfaces;
using api.Repositories.MemoryItems.Interfaces;
using api.Repositories.NotificationSettings.Interfaces;
using api.Repositories.Notifications.Interfaces;
using api.Repositories.Projects.Interfaces;
using api.Repositories.PushDevices.Interfaces;
using api.Repositories.Reminders.Interfaces;
using api.Repositories.TaskItems.Interfaces;
using api.Repositories.ToolPermissions.Interfaces;
using api.Repositories.TranscriptSegments.Interfaces;
using api.Repositories.UserSettings.Interfaces;
using api.Repositories.WorkFiles.Interfaces;
using api.Repositories.ReadAloudProfiles.Interfaces;
using api.Repositories.SpeechAbbreviations.Interfaces;
using api.Repositories.People.Interfaces;

namespace api.Managers.UserData;

/// <summary>
/// Sletter alle data, der tilhører en bruger, når brugeren slettes i web. Hvert step, der laver en tabel med UserId
/// eller gemmer filer for brugeren, tilføjer sit repository her og en linje i Documents/UserData.md.
/// Der bruges ingen transaktion: sletningen kan bare køres igen, hvis den stopper halvvejs.
/// </summary>
public class UserDataManager(
    IConversationRepository conversations,
    IToolPermissionRepository toolPermissions,
    IUserSettingRepository userSettings,
    IAvatarRepository avatars,
    IDocumentFileRepository documentFiles,
    IDocumentFolderRepository documentFolders,
    IMemoryItemRepository memoryItems,
    IMeetingRepository meetings,
    ITranscriptSegmentRepository transcriptSegments,
    IMeetingReportRepository meetingReports,
    ITaskItemRepository taskItems,
    IDeliverableRepository deliverables,
    IProjectRepository projects,
    INotificationRepository notifications,
    IPushDeviceRepository pushDevices,
    IReminderRepository reminders,
    ICalendarEventRepository calendarEvents,
    INotificationSettingRepository notificationSettings,
    IKnownUserRepository knownUsers,
    IMailboxRepository mailboxes,
    IMailMessageRepository mailMessages,
    IWorkFileRepository workFiles,
    ISpeechAbbreviationRepository speechAbbreviations,
    IReadAloudProfileRepository readAloudProfiles,
    IPersonRepository people) : IUserDataManager
{
    public async Task<DeletedUserDataDto> DeleteAllAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var result = new DeletedUserDataDto { UserId = userId };

        // Postkassen (step 20): den mister sin ejer først, så overvågningen holder op med at hente for brugeren, og så slettes de hentede mails.
        // Postkassen er stadig Systemets afsender, til en administrator vælger en ny ejer.
        result.Deleted["MailboxOwner"] = await mailboxes.ClearOwnerAsync(userId, cancellationToken);
        result.Deleted["MailMessages"] = await mailMessages.DeleteAllForUserAsync(userId, cancellationToken);

        // Assistentens arbejdsmappe (step 52): rækkerne og filerne i app_files/Workspace/.
        result.Deleted["WorkFiles"] = await workFiles.DeleteAllForUserAsync(userId, cancellationToken);

        // Notifikationer, enheder med push, påmindelser, indstillingerne for notifikationer og brugeren som kendt bruger (step 19).
        result.Deleted["Notifications"] = await notifications.DeleteAllForUserAsync(userId, cancellationToken);
        result.Deleted["PushDevices"] = await pushDevices.DeleteAllForUserAsync(userId, cancellationToken);
        result.Deleted["Reminders"] = await reminders.DeleteAllForUserAsync(userId, cancellationToken);
        result.Deleted["CalendarEvents"] = await calendarEvents.DeleteAllForUserAsync(userId, cancellationToken);
        result.Deleted["NotificationSettings"] = await notificationSettings.DeleteAllForUserAsync(userId, cancellationToken);
        result.Deleted["KnownUsers"] = await knownUsers.DeleteAllForUserAsync(userId, cancellationToken);

        // Projekterne først (step 18): noterne, samtalernes tilknytning og projektets egne opgaver forsvinder med dem.
        result.Deleted["Projects"] = await projects.DeleteAllForUserAsync(userId, cancellationToken);

        // Hukommelsen før samtalerne, som den kan henvise til (rækkerne og søgeindekset).
        result.Deleted["MemoryItems"] = await memoryItems.DeleteAllForUserAsync(userId, cancellationToken);
        result.Deleted["Conversations"] = await conversations.DeleteAllForUserAsync(userId, cancellationToken);
        result.Deleted["ToolPermissions"] = await toolPermissions.DeleteAllForUserAsync(userId, cancellationToken);
        result.Deleted["UserSettings"] = await userSettings.DeleteAllForUserAsync(userId, cancellationToken);
        result.Deleted["Avatars"] = await avatars.DeleteAllForUserAsync(userId, cancellationToken);
        result.Deleted["SpeechAbbreviations"] = await speechAbbreviations.DeleteAllForUserAsync(userId, cancellationToken);

        // Personregistret (step 73): personerne med oplysningerne og relationerne.
        result.Deleted["People"] = await people.DeleteAllForUserAsync(userId, cancellationToken);

        // Oplæsningsprofilerne (step 60) før dokumenterne, de hører til. De ville også forsvinde med dokumenterne (cascade).
        result.Deleted["ReadAloudProfiles"] = await readAloudProfiles.DeleteAllForUserAsync(userId, cancellationToken);

        // Møderne før dokumenterne: lyd, der aldrig fik sin række (en afbrudt optagelse), slettes her. Lyd med en række slettes med filerne.
        foreach (var recordingPath in await meetings.GetRecordingPathsAsync(userId, cancellationToken))
        {
            await documentFiles.DeleteRecordingAsync(recordingPath, cancellationToken);
        }

        // Leverancer, opgaver og referater før møderne (step 16). Leverancernes filer ligger i dokumenterne og slettes med dem.
        result.Deleted["Deliverables"] = await deliverables.DeleteAllForUserAsync(userId, cancellationToken);
        result.Deleted["TaskItems"] = await taskItems.DeleteAllForUserAsync(userId, cancellationToken);
        result.Deleted["MeetingReports"] = await meetingReports.DeleteAllForUserAsync(userId, cancellationToken);
        result.Deleted["TranscriptSegments"] = await transcriptSegments.DeleteAllForUserAsync(userId, cancellationToken);
        result.Deleted["Meetings"] = await meetings.DeleteAllForUserAsync(userId, cancellationToken);

        // Filerne først (rækker, versioner, afsnit og filerne på disken), så mapperne er tomme, når de slettes.
        result.Deleted["DocumentFiles"] = await documentFiles.DeleteAllForUserAsync(userId, cancellationToken);
        result.Deleted["DocumentFolders"] = await documentFolders.DeleteAllForUserAsync(userId, cancellationToken);
        return result;
    }
}
