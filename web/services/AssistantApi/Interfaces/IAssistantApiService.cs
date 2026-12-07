using web.Services.AssistantApi.Dtos.Projects;
using System.Net.Http.Headers;
using System.Net.WebSockets;
using web.Services.AssistantApi.Dtos.AiServers;
using web.Services.AssistantApi.Dtos.Calendar;
using web.Services.AssistantApi.Dtos.Assistant;
using web.Services.AssistantApi.Dtos.Common;
using web.Services.AssistantApi.Dtos.Conversations;
using web.Services.AssistantApi.Dtos.Deliverables;
using web.Services.AssistantApi.Dtos.Documents;
using web.Services.AssistantApi.Dtos.Mail;
using web.Services.AssistantApi.Dtos.Mailbox;
using web.Services.AssistantApi.Dtos.McpServers;
using web.Services.AssistantApi.Dtos.MeetingReports;
using web.Services.AssistantApi.Dtos.Meetings;
using web.Services.AssistantApi.Dtos.Memory;
using web.Services.AssistantApi.Dtos.Notifications;
using web.Services.AssistantApi.Dtos.People;
using web.Services.AssistantApi.Dtos.ModelRoles;
using web.Services.AssistantApi.Dtos.ReadAloud;
using web.Services.AssistantApi.Dtos.Reminders;
using web.Services.AssistantApi.Dtos.Settings;
using web.Services.AssistantApi.Dtos.Tools;
using web.Services.AssistantApi.Dtos.UserData;
using web.Services.AssistantApi.Dtos.WebSearch;

namespace web.Services.AssistantApi.Interfaces;

public interface IAssistantApiService
{
    /// <summary>Kan web nå api med sin nøgle og den indloggede brugers kontekst, og kan assistenten svare? Kaster aldrig ved forbindelsesfejl.</summary>
    Task<ApiStatusDto> GetStatusAsync(CancellationToken cancellationToken = default);

    /// <summary>En af den indloggede brugers samtaler med beskederne. NotFound, hvis den ikke findes eller tilhører en anden.</summary>
    Task<ApiResult<ConversationDto>> GetConversationAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Historikken: brugerens gemte samtaler, nyeste først (højst 100 ad gangen).</summary>
    /// <summary>Historikken. Uden includeProjects kun samtaler uden for projekter (siden Samtaler, step 67).</summary>
    Task<ApiResult<ConversationHistoryDto>> GetConversationsAsync(int skip, int take, bool includeProjects = false, CancellationToken cancellationToken = default);

    /// <summary>Samtaler, hvor beskederne, titlen eller resuméet passer til søgningen.</summary>
    Task<ApiResult<ConversationSearchDto>> SearchConversationsAsync(string query, int take, CancellationToken cancellationToken = default);

    Task<ApiResult> DeleteConversationAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Sletter al brugerens samtalehistorik.</summary>
    /// <summary>Sletter al samtalehistorik, eller med outsideProjects kun samtalerne uden for projekter (step 67).</summary>
    Task<ApiResult<DeleteAllConversationsResponseDto>> DeleteAllConversationsAsync(bool outsideProjects = false, CancellationToken cancellationToken = default);

    // Hukommelsen (siden Hukommelse).
    Task<ApiResult<MemoryOverviewDto>> GetMemoryAsync(CancellationToken cancellationToken = default);

    /// <summary>Tilføj hukommelse. Conflict, når det samme allerede huskes.</summary>
    Task<ApiResult<MemoryEntryDto>> CreateMemoryAsync(CreateMemoryRequestDto request, CancellationToken cancellationToken = default);

    Task<ApiResult<MemoryEntryDto>> UpdateMemoryAsync(Guid id, UpdateMemoryRequestDto request, CancellationToken cancellationToken = default);

    /// <summary>Godkender et forslag, så assistenten bruger det.</summary>
    Task<ApiResult<MemoryEntryDto>> ApproveMemoryAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Sletter en hukommelse eller afviser et forslag.</summary>
    Task<ApiResult> DeleteMemoryAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Sletter al hukommelse og alle forslag.</summary>
    Task<ApiResult<DeleteAllMemoryResponseDto>> DeleteAllMemoryAsync(CancellationToken cancellationToken = default);

    // Personregistret (siden Personregister under Hukommelse, step 74).
    Task<ApiResult<PeopleOverviewDto>> GetPeopleAsync(CancellationToken cancellationToken = default);

    /// <summary>Én person med oplysningerne og relationerne. NotFound, når personen ikke er brugerens.</summary>
    Task<ApiResult<PersonDetailsDto>> GetPersonAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Opretter en person. BadRequest med felterne ved ugyldigt input, Conflict ved dubletter, grænser og en relation til brugeren, før brugeren findes.</summary>
    Task<ApiResult<PersonDetailsDto>> CreatePersonAsync(CreatePersonRequestDto request, CancellationToken cancellationToken = default);

    Task<ApiResult<PersonDetailsDto>> UpdatePersonAsync(Guid id, UpdatePersonRequestDto request, CancellationToken cancellationToken = default);

    /// <summary>Sletter personen med oplysningerne og relationerne.</summary>
    Task<ApiResult> DeletePersonAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Tilføjer en oplysning. Conflict, når personen har den samme, eller har 200.</summary>
    Task<ApiResult<PersonFactDto>> AddPersonFactAsync(Guid id, PersonFactRequestDto request, CancellationToken cancellationToken = default);

    Task<ApiResult<PersonFactDto>> UpdatePersonFactAsync(Guid id, Guid factId, PersonFactRequestDto request, CancellationToken cancellationToken = default);

    Task<ApiResult> DeletePersonFactAsync(Guid id, Guid factId, CancellationToken cancellationToken = default);

    /// <summary>Den anden person er Type for personen. Conflict, når de to allerede har en relation.</summary>
    Task<ApiResult<PersonRelationDto>> AddPersonRelationAsync(Guid id, AddPersonRelationRequestDto request, CancellationToken cancellationToken = default);

    Task<ApiResult> DeletePersonRelationAsync(Guid id, Guid relationId, CancellationToken cancellationToken = default);

    /// <summary>Sletter hele personregistret.</summary>
    Task<ApiResult<DeleteAllPeopleResponseDto>> DeleteAllPeopleAsync(CancellationToken cancellationToken = default);

    /// <summary>Sletter alle brugerens data i api. Kræver en indlogget administrator.</summary>
    Task<ApiResult<DeleteUserDataResponseDto>> DeleteUserDataAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Åbner realtidskanalen til api på vegne af den indloggede bruger.</summary>
    Task<WebSocket> ConnectRealtimeAsync(CancellationToken cancellationToken = default);

    // AI-servere og modeller. Kræver en indlogget administrator.
    Task<ApiResult<List<AiServerTypeDto>>> GetAiServerTypesAsync(CancellationToken cancellationToken = default);

    Task<ApiResult<List<AiServerDto>>> GetAiServersAsync(CancellationToken cancellationToken = default);

    Task<ApiResult<AiServerDto>> GetAiServerAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Find automatisk: de servertyper, der svarer på adressen.</summary>
    Task<ApiResult<DetectAiServerResponseDto>> DetectAiServerAsync(DetectAiServerRequestDto request, CancellationToken cancellationToken = default);

    Task<ApiResult<AiServerDto>> CreateAiServerAsync(CreateAiServerRequestDto request, CancellationToken cancellationToken = default);

    Task<ApiResult<AiServerDto>> UpdateAiServerAsync(Guid id, UpdateAiServerRequestDto request, CancellationToken cancellationToken = default);

    Task<ApiResult> DeleteAiServerAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Test forbindelse. Svarer Success, også når serveren ikke svarer (Ok = false med beskeden).</summary>
    Task<ApiResult<TestAiServerResponseDto>> TestAiServerAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Modeloversigten. Unavailable, når serveren ikke svarer.</summary>
    Task<ApiResult<ModelOverviewResponseDto>> GetAiServerModelsAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>De aktiverede modeller uden kald til serveren.</summary>
    Task<ApiResult<List<EnabledModelDto>>> GetEnabledModelsAsync(Guid serverId, CancellationToken cancellationToken = default);

    Task<ApiResult<EnabledModelDto>> GetEnabledModelAsync(Guid modelId, CancellationToken cancellationToken = default);

    Task<ApiResult<EnabledModelDto>> EnableModelAsync(Guid serverId, EnableModelRequestDto request, CancellationToken cancellationToken = default);

    Task<ApiResult<EnabledModelDto>> UpdateEnabledModelAsync(Guid modelId, UpdateEnabledModelRequestDto request, CancellationToken cancellationToken = default);

    Task<ApiResult> DisableModelAsync(Guid modelId, CancellationToken cancellationToken = default);

    Task<ApiResult> UnloadModelAsync(Guid serverId, UnloadModelRequestDto request, CancellationToken cancellationToken = default);

    Task<ApiResult<ModelOperationDto>> StartModelOperationAsync(Guid serverId, StartOperationRequestDto request, CancellationToken cancellationToken = default);

    Task<ApiResult<List<ModelOperationDto>>> GetModelOperationsAsync(Guid serverId, CancellationToken cancellationToken = default);

    Task<ApiResult> CancelModelOperationAsync(Guid operationId, CancellationToken cancellationToken = default);

    // GPU-profiler og modelroller. Kræver en indlogget administrator.
    Task<ApiResult<GpuProfileDto>> GetGpuProfileAsync(Guid serverId, CancellationToken cancellationToken = default);

    Task<ApiResult<GpuProfileDto>> UpdateGpuProfileAsync(Guid serverId, UpdateGpuProfileRequestDto request, CancellationToken cancellationToken = default);

    Task<ApiResult<ModelRolesOverviewDto>> GetModelRolesAsync(CancellationToken cancellationToken = default);

    /// <summary>Gemmer alle roller. BadRequest med fejlene pr. rolle (nøglen er rollen), når en rolle er ugyldig eller ikke passer i VRAM.</summary>
    /// <summary>Status for embeddings til søgning (step 25): rollens model og antal tekster med en embedding pr. type.</summary>
    Task<ApiResult<EmbeddingStatusDto>> GetEmbeddingStatusAsync(CancellationToken cancellationToken = default);
    Task<ApiResult<ModelRolesOverviewDto>> SaveModelRolesAsync(SaveModelRolesRequestDto request, CancellationToken cancellationToken = default);

    // Værktøjer og tilladelser (siden Funktioner).
    Task<ApiResult<List<ToolDto>>> GetToolsAsync(CancellationToken cancellationToken = default);

    /// <summary>Gemmer den indloggede brugers tilladelser. BadRequest med fejlen pr. værktøj, når et navn ikke findes.</summary>
    Task<ApiResult<List<ToolDto>>> UpdateToolPermissionsAsync(UpdateToolPermissionsRequestDto request, CancellationToken cancellationToken = default);

    /// <summary>Slår værktøjer fra eller til for alle. Kræver en indlogget administrator.</summary>
    Task<ApiResult<List<ToolDto>>> UpdateToolPolicyAsync(UpdateToolPolicyRequestDto request, CancellationToken cancellationToken = default);

    /// <summary>Test modeller: indlæser rollernes modeller og måler svartid og VRAM. Kan tage flere minutter ved kold indlæsning.</summary>
    Task<ApiResult<List<RoleTestResultDto>>> TestModelRolesAsync(string? role = null, CancellationToken cancellationToken = default);

    /// <summary>Den indloggede brugers indstillinger, eller standardindstillingerne, og assistentens billede.</summary>
    Task<ApiResult<SettingsDto>> GetSettingsAsync(CancellationToken cancellationToken = default);

    /// <summary>Gemmer alle indstillingerne. BadRequest med fejl pr. felt, fx et tomt navn.</summary>
    Task<ApiResult<SettingsDto>> UpdateSettingsAsync(UpdateSettingsRequestDto request, CancellationToken cancellationToken = default);

    /// <summary>Uploader assistentens billede (PNG, JPEG eller WebP på højst 2 MB). BadRequest med fejlen i feltet file.</summary>
    Task<ApiResult<AvatarDto>> UploadAvatarAsync(Stream content, string fileName, string contentType, CancellationToken cancellationToken = default);

    /// <summary>Assistentens billede, eller NotFound, når brugeren ikke har et.</summary>
    Task<ApiResult<AvatarImageDto>> GetAvatarAsync(CancellationToken cancellationToken = default);

    /// <summary>Sletter assistentens billede. NotFound, når der ikke er et.</summary>
    Task<ApiResult> DeleteAvatarAsync(CancellationToken cancellationToken = default);

    /// <summary>Eksempel på prompt: systembeskeden, en ny samtale ville starte med, med navnet og Soul'en (også før de er gemt).</summary>
    Task<ApiResult<PreviewPromptResponseDto>> PreviewPromptAsync(PreviewPromptRequestDto request, CancellationToken cancellationToken = default);

    // Dokumenter (api's DocumentsController)
    Task<ApiResult<DocumentTreeDto>> GetDocumentTreeAsync(CancellationToken cancellationToken = default);
    Task<ApiResult<DocumentFolderDto>> GetDocumentFolderAsync(Guid? id, CancellationToken cancellationToken = default);
    Task<ApiResult<DocumentFolderResultDto>> CreateDocumentFolderAsync(CreateDocumentFolderRequestDto request, CancellationToken cancellationToken = default);
    Task<ApiResult<DocumentFolderResultDto>> UpdateDocumentFolderAsync(Guid id, UpdateDocumentFolderRequestDto request, CancellationToken cancellationToken = default);
    Task<ApiResult> DeleteDocumentFolderAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ApiResult<DocumentFileResultDto>> CreateDocumentFileAsync(CreateDocumentFileRequestDto request, CancellationToken cancellationToken = default);
    Task<ApiResult<DocumentFileResultDto>> UploadDocumentAsync(Guid folderId, Stream content, string fileName, string contentType, CancellationToken cancellationToken = default);
    Task<ApiResult<DocumentFileResultDto>> AttachDocumentAsync(Stream content, string fileName, string contentType, CancellationToken cancellationToken = default);

    /// <summary>Det, der kan uploades og laves til Markdown (step 54): endelserne, den største fil og en kort oversigt.</summary>
    Task<ApiResult<DocumentUploadTypesDto>> GetDocumentUploadTypesAsync(CancellationToken cancellationToken = default);
    Task<ApiResult<DocumentFileDto>> GetDocumentFileAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ApiResult<DownloadDto>> OpenDocumentDownloadAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Et Markdown-dokument som Word (step 25). BadRequest for andre filer end .md.</summary>
    Task<ApiResult<DownloadDto>> OpenDocumentDocxAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Et Markdown-dokument som Word, Excel eller PDF (step 55, format docx, xlsx eller pdf). BadRequest for et andet format og andre filer end .md.</summary>
    Task<ApiResult<DownloadDto>> OpenDocumentExportAsync(Guid id, string format, CancellationToken cancellationToken = default);
    Task<ApiResult<DocumentFileResultDto>> UpdateDocumentContentAsync(Guid id, UpdateDocumentContentRequestDto request, CancellationToken cancellationToken = default);
    Task<ApiResult<DocumentFileResultDto>> UpdateDocumentFileAsync(Guid id, UpdateDocumentFileRequestDto request, CancellationToken cancellationToken = default);
    Task<ApiResult> DeleteDocumentFileAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ApiResult<DocumentTrashDto>> GetDocumentTrashAsync(CancellationToken cancellationToken = default);
    Task<ApiResult<DocumentFolderResultDto>> RestoreDocumentFolderAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ApiResult<DocumentFileResultDto>> RestoreDocumentFileAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ApiResult> PurgeDocumentFolderAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ApiResult> PurgeDocumentFileAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ApiResult<EmptyTrashResultDto>> EmptyDocumentTrashAsync(CancellationToken cancellationToken = default);
    Task<ApiResult<DocumentVersionsDto>> GetDocumentVersionsAsync(Guid fileId, CancellationToken cancellationToken = default);
    Task<ApiResult<DocumentVersionDto>> GetDocumentVersionAsync(Guid versionId, CancellationToken cancellationToken = default);
    Task<ApiResult<DocumentFileResultDto>> RestoreDocumentVersionAsync(Guid versionId, CancellationToken cancellationToken = default);
    Task<ApiResult<DocumentSearchDto>> SearchDocumentsAsync(string query, int take, CancellationToken cancellationToken = default);
    Task<ApiResult<DocumentChunkDto>> GetDocumentChunkAsync(Guid fileId, int ordinal, CancellationToken cancellationToken = default);

    // Websøgning (api's WebSearchController, kun administratorer)
    Task<ApiResult<WebSearchDto>> GetWebSearchAsync(CancellationToken cancellationToken = default);
    Task<ApiResult<SaveWebSearchResponseDto>> SaveWebSearchAsync(SaveWebSearchRequestDto request, CancellationToken cancellationToken = default);
    Task<ApiResult> DeleteWebSearchAsync(CancellationToken cancellationToken = default);

    /// <summary>Test forbindelse med en testsøgning. NotFound, når der ingen søgetjeneste er.</summary>
    Task<ApiResult<TestWebSearchResponseDto>> TestWebSearchAsync(CancellationToken cancellationToken = default);

    // Eksterne MCP-servere (api's McpServersController, kun administratorer)
    Task<ApiResult<List<McpServerDto>>> GetMcpServersAsync(CancellationToken cancellationToken = default);
    Task<ApiResult<McpServerDto>> GetMcpServerAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ApiResult<McpServerDto>> CreateMcpServerAsync(CreateMcpServerRequestDto request, CancellationToken cancellationToken = default);
    Task<ApiResult<McpServerDto>> UpdateMcpServerAsync(Guid id, UpdateMcpServerRequestDto request, CancellationToken cancellationToken = default);
    Task<ApiResult> DeleteMcpServerAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Test forbindelse: henter og gemmer serverens værktøjsliste. Ok er false, når serveren ikke svarer.</summary>
    Task<ApiResult<TestMcpServerResponseDto>> TestMcpServerAsync(Guid id, CancellationToken cancellationToken = default);

    Task<ApiResult<McpToolsDto>> GetMcpToolsAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ApiResult<McpToolsDto>> UpdateMcpToolsAsync(Guid id, UpdateMcpToolsRequestDto request, CancellationToken cancellationToken = default);

    // Møder (api's MeetingsController, step 15). Optagelsen går over realtidskanalen.
    Task<ApiResult<List<MeetingListItemDto>>> GetMeetingsAsync(CancellationToken cancellationToken = default);
    Task<ApiResult<MeetingDto>> GetMeetingAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Opretter mødet og dets mappe. BadRequest uden samtykke (feltet ConsentConfirmed) eller titel.</summary>
    Task<ApiResult<MeetingDto>> CreateMeetingAsync(CreateMeetingRequestDto request, CancellationToken cancellationToken = default);

    Task<ApiResult<MeetingDto>> UpdateMeetingAsync(Guid id, UpdateMeetingRequestDto request, CancellationToken cancellationToken = default);
    Task<ApiResult<MeetingNoteDto>> AddMeetingNoteAsync(Guid id, AddMeetingNoteRequestDto request, CancellationToken cancellationToken = default);
    Task<ApiResult> DeleteMeetingNoteAsync(Guid id, Guid noteId, CancellationToken cancellationToken = default);
    Task<ApiResult<MeetingMarkerDto>> AddMeetingMarkerAsync(Guid id, AddMeetingMarkerRequestDto request, CancellationToken cancellationToken = default);
    Task<ApiResult> DeleteMeetingMarkerAsync(Guid id, Guid markerId, CancellationToken cancellationToken = default);
    Task<ApiResult<MeetingAudioOverviewDto>> GetMeetingAudioOverviewAsync(CancellationToken cancellationToken = default);

    /// <summary>Lyden i papirkurven. Conflict, mens der optages, og NotFound uden lyd.</summary>
    Task<ApiResult> DeleteMeetingAudioAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Sletter mødet og lægger mappen i papirkurven. Conflict, mens der optages.</summary>
    Task<ApiResult> DeleteMeetingAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Lyden som en stream med Range (206), så afspilleren kan springe. NotFound uden lyd eller i papirkurven.</summary>
    Task<ApiResult<MeetingAudioStreamDto>> OpenMeetingAudioAsync(Guid id, RangeHeaderValue? range, CancellationToken cancellationToken = default);

    // Referater og leverancer (step 16)
    Task<ApiResult<MeetingReportDto>> GetMeetingReportAsync(Guid meetingId, CancellationToken cancellationToken = default);
    Task<ApiResult> UpdateMeetingReportSummaryAsync(Guid meetingId, UpdateReportSummaryRequestDto request, CancellationToken cancellationToken = default);
    Task<ApiResult> UpdateMeetingReportItemsAsync(Guid meetingId, UpdateReportItemsRequestDto request, CancellationToken cancellationToken = default);
    Task<ApiResult> ApproveMeetingReportAsync(Guid meetingId, CancellationToken cancellationToken = default);
    Task<ApiResult> RegenerateMeetingReportAsync(Guid meetingId, CancellationToken cancellationToken = default);
    Task<ApiResult> RetranscribeMeetingAsync(Guid meetingId, CancellationToken cancellationToken = default);
    Task<ApiResult> DecideMeetingReportAsync(Guid meetingId, DecideReportRequestDto request, CancellationToken cancellationToken = default);
    Task<ApiResult<ReportTaskDto>> AddMeetingReportTaskAsync(Guid meetingId, ReportTaskRequestDto request, CancellationToken cancellationToken = default);
    Task<ApiResult> UpdateMeetingReportTaskAsync(Guid taskId, ReportTaskRequestDto request, CancellationToken cancellationToken = default);
    Task<ApiResult> SetMeetingReportTaskDoneAsync(Guid taskId, SetReportTaskDoneRequestDto request, CancellationToken cancellationToken = default);
    Task<ApiResult> DeleteMeetingReportTaskAsync(Guid taskId, CancellationToken cancellationToken = default);
    Task<ApiResult<MeetingReportExportDto>> ExportMeetingReportAsync(Guid meetingId, CancellationToken cancellationToken = default);

    /// <summary>Referatet som Word (step 25). NotFound, når referatet ikke er klar.</summary>
    Task<ApiResult<DownloadDto>> OpenMeetingReportDocxAsync(Guid meetingId, CancellationToken cancellationToken = default);
    /// <summary>Forslagene under mødet (beslutninger og opgaver) med status (step 17).</summary>
    Task<ApiResult<List<MeetingSuggestionDto>>> GetMeetingSuggestionsAsync(Guid meetingId, CancellationToken cancellationToken = default);

    /// <summary>Bekræfter et forslag under mødet, evt. rettet. Conflict, når mødet er stoppet.</summary>
    Task<ApiResult<MeetingSuggestionDto>> ConfirmMeetingSuggestionAsync(Guid id, ConfirmSuggestionRequestDto request, CancellationToken cancellationToken = default);

    /// <summary>Afviser et forslag under mødet. Conflict, når mødet er stoppet.</summary>
    Task<ApiResult> RejectMeetingSuggestionAsync(Guid id, CancellationToken cancellationToken = default);

    Task<ApiResult<List<DeliverableDto>>> GetDeliverablesAsync(Guid? meetingId, CancellationToken cancellationToken = default);
    Task<ApiResult<CreatedDeliverableDto>> CreateDeliverableAsync(CreateDeliverableRequestDto request, CancellationToken cancellationToken = default);
    Task<ApiResult> RetryDeliverableAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Brugerens projekter med mappen og antallet af samtaler, møder og åbne opgaver (step 18).</summary>
    Task<ApiResult<List<ProjectDto>>> GetProjectsAsync(CancellationToken cancellationToken = default);

    /// <summary>Projektet med noter, samtaler, møder, opgaver og leverancer. NotFound for andres.</summary>
    Task<ApiResult<ProjectDetailsDto>> GetProjectAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Opretter projektet og mappen "Projekter/&lt;navn&gt;". BadRequest med fejlen på feltet, fx et navn, der er taget.</summary>
    Task<ApiResult<ProjectDto>> CreateProjectAsync(SaveProjectRequestDto request, CancellationToken cancellationToken = default);

    /// <summary>Retter projektet. Et nyt navn omdøber mappen.</summary>
    Task<ApiResult<ProjectDto>> UpdateProjectAsync(Guid id, SaveProjectRequestDto request, CancellationToken cancellationToken = default);

    /// <summary>Sletter projektet og lægger mappen i papirkurven. Samtaler og møder bliver.</summary>
    Task<ApiResult> DeleteProjectAsync(Guid id, CancellationToken cancellationToken = default);

    Task<ApiResult<ProjectNoteDto>> AddProjectNoteAsync(Guid id, ProjectNoteRequestDto request, CancellationToken cancellationToken = default);

    Task<ApiResult<ProjectNoteDto>> UpdateProjectNoteAsync(Guid noteId, ProjectNoteRequestDto request, CancellationToken cancellationToken = default);

    Task<ApiResult> DeleteProjectNoteAsync(Guid noteId, CancellationToken cancellationToken = default);

    /// <summary>Knytter en samtale eller et møde til et projekt, eller fjerner tilknytningen (ProjectId null).</summary>
    Task<ApiResult> LinkToProjectAsync(LinkProjectRequestDto request, CancellationToken cancellationToken = default);

    /// <summary>En opgave i projektet. BadRequest med fejlen på feltet.</summary>
    Task<ApiResult<ProjectTaskDto>> AddProjectTaskAsync(Guid id, AddProjectTaskRequestDto request, CancellationToken cancellationToken = default);

    /// <summary>Overblik: de nyeste samtaler og møder, åbne opgaver og de aktive projekter.</summary>
    Task<ApiResult<OverviewDto>> GetOverviewAsync(CancellationToken cancellationToken = default);

    // Notifikationer (step 19)

    /// <summary>De nyeste notifikationer (højst take) og antallet af ulæste.</summary>
    Task<ApiResult<NotificationListDto>> GetNotificationsAsync(int take, CancellationToken cancellationToken = default);

    Task<ApiResult<UnreadCountDto>> CountUnreadNotificationsAsync(CancellationToken cancellationToken = default);

    /// <summary>Markér som læst. Svaret har siden, notifikationen åbner. NotFound, når den ikke findes.</summary>
    Task<ApiResult<MarkReadResultDto>> MarkNotificationReadAsync(Guid id, CancellationToken cancellationToken = default);

    Task<ApiResult> MarkAllNotificationsReadAsync(CancellationToken cancellationToken = default);

    Task<ApiResult<NotificationSettingsDto>> GetNotificationSettingsAsync(CancellationToken cancellationToken = default);

    /// <summary>Hele sættet. BadRequest med fejlen på feltet.</summary>
    Task<ApiResult> SaveNotificationSettingsAsync(SaveNotificationSettingsRequestDto request, CancellationToken cancellationToken = default);

    /// <summary>Appens offentlige VAPID-nøgle.</summary>
    Task<ApiResult<PushConfigDto>> GetPushConfigAsync(CancellationToken cancellationToken = default);

    Task<ApiResult<List<PushDeviceDto>>> GetPushDevicesAsync(CancellationToken cancellationToken = default);

    /// <summary>Browserens abonnement. BadRequest, når adressen ikke er en kendt push-tjeneste, eller nøglerne er ugyldige.</summary>
    Task<ApiResult<PushDeviceDto>> RegisterPushDeviceAsync(RegisterPushDeviceRequestDto request, CancellationToken cancellationToken = default);

    /// <summary>Browseren har slået push fra. NotFound, når api ikke kender abonnementet.</summary>
    Task<ApiResult> UnregisterPushDeviceAsync(UnregisterPushDeviceRequestDto request, CancellationToken cancellationToken = default);

    Task<ApiResult> DeletePushDeviceAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>En push til alle brugerens enheder uden om indstillingerne.</summary>
    Task<ApiResult<SendTestPushResultDto>> SendTestPushAsync(CancellationToken cancellationToken = default);

    // Påmindelser (step 19)

    Task<ApiResult<List<ReminderDto>>> GetRemindersAsync(CancellationToken cancellationToken = default);

    Task<ApiResult<ReminderDto>> GetReminderAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Opretter påmindelsen. BadRequest med fejlen på feltet, fx et tidspunkt, der er gået.</summary>
    Task<ApiResult<ReminderDto>> CreateReminderAsync(SaveReminderRequestDto request, CancellationToken cancellationToken = default);

    Task<ApiResult<ReminderDto>> UpdateReminderAsync(Guid id, SaveReminderRequestDto request, CancellationToken cancellationToken = default);

    /// <summary>Udsæt til et nyt tidspunkt. En afsluttet påmindelse bliver aktiv igen.</summary>
    Task<ApiResult<ReminderDto>> SnoozeReminderAsync(Guid id, SnoozeReminderRequestDto request, CancellationToken cancellationToken = default);

    Task<ApiResult> DeleteReminderAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Brugerens egne forkortelser til oplæsning, sorteret efter forkortelsen (step 58).</summary>
    Task<ApiResult<List<SpeechAbbreviationDto>>> GetSpeechAbbreviationsAsync(CancellationToken cancellationToken = default);

    /// <summary>De indbyggede forkortelser med alle stavemåder.</summary>
    Task<ApiResult<List<BuiltInSpeechAbbreviationDto>>> GetBuiltInSpeechAbbreviationsAsync(CancellationToken cancellationToken = default);

    Task<ApiResult<SpeechAbbreviationDto>> GetSpeechAbbreviationAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Conflict, når brugeren allerede har forkortelsen.</summary>
    Task<ApiResult<SpeechAbbreviationDto>> CreateSpeechAbbreviationAsync(SaveSpeechAbbreviationRequestDto request, CancellationToken cancellationToken = default);

    /// <summary>NotFound, når den ikke findes, og Conflict, når den nye stavemåde er en anden af brugerens forkortelser.</summary>
    Task<ApiResult<SpeechAbbreviationDto>> UpdateSpeechAbbreviationAsync(Guid id, SaveSpeechAbbreviationRequestDto request, CancellationToken cancellationToken = default);

    Task<ApiResult> DeleteSpeechAbbreviationAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Prøv oplæsningen: teksten delt i sætninger, som den står, og som stemmen siger den.</summary>
    Task<ApiResult<ReadAloudPreviewDto>> PreviewReadAloudAsync(ReadAloudTextRequestDto request, CancellationToken cancellationToken = default);

    /// <summary>Prøv oplæsningen: teksten som WAV med brugerens stemme. BadRequest uden noget at læse op, Conflict uden Tale ud.</summary>
    Task<ApiResult<DownloadDto>> SpeakReadAloudAsync(ReadAloudTextRequestDto request, CancellationToken cancellationToken = default);

    // Kalenderen (step 21, AssistantApiService.Calendar.cs)

    /// <summary>Forekomsterne, der overlapper perioden (UTC, højst 100 dage), efter start. Aflyste gange er ikke med.</summary>
    Task<ApiResult<List<CalendarOccurrenceDto>>> GetCalendarOccurrencesAsync(DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default);

    Task<ApiResult<CalendarEventDto>> GetCalendarEventAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Opretter aftalen. BadRequest med fejlen på feltet (fx EndsAt, når den slutter, før den begynder).</summary>
    Task<ApiResult<CalendarEventDto>> CreateCalendarEventAsync(SaveCalendarEventRequestDto request, CancellationToken cancellationToken = default);

    /// <summary>Retter hele serien. NotFound, når aftalen ikke findes.</summary>
    Task<ApiResult<CalendarEventDto>> UpdateCalendarEventAsync(Guid id, SaveCalendarEventRequestDto request, CancellationToken cancellationToken = default);

    /// <summary>Aflyser én gang af en aftale, der gentages. BadRequest, når aftalen ikke er den dag.</summary>
    Task<ApiResult> CancelCalendarOccurrenceAsync(Guid id, CancelCalendarOccurrenceRequestDto request, CancellationToken cancellationToken = default);

    Task<ApiResult> DeleteCalendarEventAsync(Guid id, CancellationToken cancellationToken = default);

    // Postkassen og mail (step 20, AssistantApiService.Mail.cs)
    Task<ApiResult<GetMailboxDto>> GetMailboxAsync(CancellationToken cancellationToken = default);

    Task<ApiResult<MailboxDto>> SaveMailboxAsync(SaveMailboxRequestDto request, CancellationToken cancellationToken = default);

    Task<ApiResult> DeleteMailboxAsync(CancellationToken cancellationToken = default);

    Task<ApiResult<TestMailboxResponseDto>> TestMailboxAsync(CancellationToken cancellationToken = default);

    Task<ApiResult<MailStatusDto>> GetMailStatusAsync(CancellationToken cancellationToken = default);

    Task<ApiResult<MailListDto>> GetMailsAsync(int skip, int take, string? query, CancellationToken cancellationToken = default);

    Task<ApiResult<MailDto>> GetMailAsync(Guid id, CancellationToken cancellationToken = default);

    Task<ApiResult> MarkMailReadAsync(Guid id, bool isRead, CancellationToken cancellationToken = default);

    Task<ApiResult> DeleteMailAsync(Guid id, CancellationToken cancellationToken = default);

    Task<ApiResult<MailAttachmentDownloadDto>> OpenMailAttachmentAsync(Guid id, Guid attachmentId, CancellationToken cancellationToken = default);

    Task<ApiResult<SavedMailAttachmentDto>> SaveMailAttachmentAsync(Guid id, SaveMailAttachmentRequestDto request, CancellationToken cancellationToken = default);

    Task<ApiResult<SentMailDto>> SendMailAsync(SendMailRequestDto request, CancellationToken cancellationToken = default);

    Task<ApiResult<DeliverableDto>> GetDeliverableAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Kan api sende systemets mails? Kaldes uden bruger-kontekst (Glemt adgangskode?).</summary>
    Task<ApiResult<Dtos.SystemMail.SystemMailStatusDto>> GetSystemMailStatusAsync(CancellationToken cancellationToken = default);

    /// <summary>Sender en mail fra Systemets afsender. Kaldes uden bruger-kontekst.</summary>
    Task<ApiResult> SendSystemMailAsync(Dtos.SystemMail.SendSystemMailRequestDto request, CancellationToken cancellationToken = default);
}
